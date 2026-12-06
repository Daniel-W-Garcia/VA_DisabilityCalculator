namespace VACalculatorApp;

public enum SudokuLevel { Easy, Medium, Hard }

/// <summary>The least reasoning that finishes a puzzle.</summary>
public enum SudokuReasoning
{
    /// <summary>"Only one number fits this cell" and "only one cell in this row, column or box takes this number".</summary>
    Simple,

    /// <summary>
    /// The simple steps plus: a number confined to one line inside a box (or one box inside a line), two cells of a
    /// unit sharing the same two candidates, and two numbers confined to the same two cells of a unit.
    /// </summary>
    NextTier,

    /// <summary>Not finished by any of the steps above.</summary>
    Beyond,
}

/// <summary>The next-tier steps, so a test can switch one off and show that a puzzle needs it.</summary>
[Flags]
internal enum SudokuSteps
{
    None = 0,
    LineInBox = 1,
    BoxInLine = 2,
    SharedPair = 4,
    ConfinedPair = 8,
    All = LineInBox | BoxInLine | SharedPair | ConfinedPair,
}

/// <summary>Grades a puzzle by solving it the way a person would, with a fixed set of steps and no guessing.</summary>
public static class SudokuGrader
{
    // Where a box and a row or column overlap: the three cells they share, and what is left of each.
    private static readonly (int[] Shared, int[] RestOfBox, int[] RestOfLine)[] Crossings = BuildCrossings();

    private static (int[], int[], int[])[] BuildCrossings()
    {
        var crossings = new List<(int[], int[], int[])>();
        for (int box = 18; box < 27; box++)
        {
            for (int line = 0; line < 18; line++)
            {
                int[] shared = SudokuSolver.Units[box].Intersect(SudokuSolver.Units[line]).ToArray();
                if (shared.Length == 0) continue;
                crossings.Add((shared, SudokuSolver.Units[box].Except(shared).ToArray(), SudokuSolver.Units[line].Except(shared).ToArray()));
            }
        }
        return crossings.ToArray();
    }

    /// <summary>
    /// The least reasoning that finishes the puzzle. <see cref="SudokuReasoning.Beyond"/> says only that the steps
    /// this class knows do not finish it; it does not say the puzzle has a solution.
    /// </summary>
    public static SudokuReasoning Grade(IReadOnlyList<int> givens) =>
        TrySolve(givens, SudokuReasoning.Simple, out _) ? SudokuReasoning.Simple
        : TrySolve(givens, SudokuReasoning.NextTier, out _) ? SudokuReasoning.NextTier
        : SudokuReasoning.Beyond;

    /// <summary>
    /// True if the puzzle can be finished with this much reasoning. The steps never guess, so a puzzle they finish
    /// has exactly one solution. With <see cref="SudokuReasoning.Beyond"/>: true if it has exactly one solution.
    /// </summary>
    public static bool FinishesWith(IReadOnlyList<int> givens, SudokuReasoning reasoning) =>
        reasoning == SudokuReasoning.Beyond
            ? SudokuSolver.CountSolutions(givens) == 1
            : TrySolve(givens, reasoning, out _);

    /// <summary>Solves as far as the steps go. <paramref name="reached"/> is a copy holding everything filled in.</summary>
    internal static bool TrySolve(IReadOnlyList<int> givens, SudokuReasoning reasoning, out int[] reached, SudokuSteps steps = SudokuSteps.All)
    {
        reached = givens.ToArray();
        if (SudokuSolver.BreaksARule(reached)) return false;

        var candidates = new int[SudokuSolver.CellCount];
        int empty = 0;
        for (int cell = 0; cell < SudokuSolver.CellCount; cell++)
        {
            if (reached[cell] != 0) continue;
            candidates[cell] = SudokuSolver.Candidates(reached, cell);
            empty++;
        }

        while (empty > 0)
        {
            int placed = PlaceSingles(reached, candidates);
            if (placed > 0)
            {
                empty -= placed;
                continue;
            }
            if (reasoning == SudokuReasoning.Simple || !Narrow(candidates, steps)) return false;
        }
        return true;
    }

    // The two simple steps. Returns how many cells were filled.
    private static int PlaceSingles(int[] grid, int[] candidates)
    {
        int placed = 0;

        // Only one number fits this cell.
        for (int cell = 0; cell < SudokuSolver.CellCount; cell++)
        {
            int mask = candidates[cell];
            if (grid[cell] == 0 && mask != 0 && (mask & (mask - 1)) == 0)
            {
                Place(grid, candidates, cell, int.TrailingZeroCount(mask) + 1);
                placed++;
            }
        }

        // Only one cell in this unit takes this number.
        foreach (int[] unit in SudokuSolver.Units)
        {
            for (int digit = 1; digit <= SudokuSolver.Side; digit++)
            {
                int bit = 1 << (digit - 1), home = -1, count = 0;
                foreach (int cell in unit)
                {
                    if ((candidates[cell] & bit) == 0) continue;
                    home = cell;
                    count++;
                }
                if (count == 1)
                {
                    Place(grid, candidates, home, digit);
                    placed++;
                }
            }
        }
        return placed;
    }

    private static void Place(int[] grid, int[] candidates, int cell, int digit)
    {
        grid[cell] = digit;
        candidates[cell] = 0;
        foreach (int peer in SudokuSolver.Peers[cell]) candidates[peer] &= ~(1 << (digit - 1));
    }

    // The next-tier steps. They fill nothing in; they rule candidates out. Returns whether any was ruled out.
    private static bool Narrow(int[] candidates, SudokuSteps steps)
    {
        bool narrowed = false;

        foreach ((int[] shared, int[] restOfBox, int[] restOfLine) in Crossings)
        {
            int inShared = Union(candidates, shared), inBox = Union(candidates, restOfBox), inLine = Union(candidates, restOfLine);

            // Inside the box the number sits only on this line: it cannot be anywhere else on the line.
            if ((steps & SudokuSteps.LineInBox) != 0) narrowed |= Remove(candidates, restOfLine, inShared & ~inBox);

            // On the line the number sits only inside this box: it cannot be anywhere else in the box.
            if ((steps & SudokuSteps.BoxInLine) != 0) narrowed |= Remove(candidates, restOfBox, inShared & ~inLine);
        }

        foreach (int[] unit in SudokuSolver.Units)
        {
            if ((steps & SudokuSteps.SharedPair) != 0)
            {
                // Two cells with the same two candidates: no other cell of the unit can hold either number.
                for (int first = 0; first < unit.Length; first++)
                {
                    int pair = candidates[unit[first]];
                    if (int.PopCount(pair) != 2) continue;

                    for (int second = first + 1; second < unit.Length; second++)
                    {
                        if (candidates[unit[second]] != pair) continue;

                        foreach (int cell in unit)
                        {
                            if (cell == unit[first] || cell == unit[second] || (candidates[cell] & pair) == 0) continue;
                            candidates[cell] &= ~pair;
                            narrowed = true;
                        }
                    }
                }
            }

            if ((steps & SudokuSteps.ConfinedPair) != 0)
            {
                // Two numbers that fit only the same two cells: those cells can hold nothing else.
                var places = new int[SudokuSolver.Side];
                for (int digit = 0; digit < SudokuSolver.Side; digit++)
                {
                    for (int place = 0; place < unit.Length; place++)
                    {
                        if ((candidates[unit[place]] & (1 << digit)) != 0) places[digit] |= 1 << place;
                    }
                }
                for (int first = 0; first < SudokuSolver.Side; first++)
                {
                    if (int.PopCount(places[first]) != 2) continue;

                    for (int second = first + 1; second < SudokuSolver.Side; second++)
                    {
                        if (places[second] != places[first]) continue;

                        int pair = (1 << first) | (1 << second);
                        for (int place = 0; place < unit.Length; place++)
                        {
                            if ((places[first] & (1 << place)) == 0 || (candidates[unit[place]] & ~pair) == 0) continue;
                            candidates[unit[place]] &= pair;
                            narrowed = true;
                        }
                    }
                }
            }
        }
        return narrowed;
    }

    private static int Union(int[] candidates, int[] cells)
    {
        int union = 0;
        foreach (int cell in cells) union |= candidates[cell];
        return union;
    }

    private static bool Remove(int[] candidates, int[] cells, int mask)
    {
        if (mask == 0) return false;

        bool removed = false;
        foreach (int cell in cells)
        {
            if ((candidates[cell] & mask) == 0) continue;
            candidates[cell] &= ~mask;
            removed = true;
        }
        return removed;
    }
}
