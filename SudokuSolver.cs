namespace VACalculatorApp;

/// <summary>
/// The rules of Sudoku and a solver. A grid is 81 values, row by row, with 0 for an empty cell.
/// </summary>
public static class SudokuSolver
{
    public const int Side = 9;
    public const int CellCount = Side * Side;

    /// <summary>What <see cref="CountSolutions(IReadOnlyList{int}, int)"/> answers when the search was given up.</summary>
    public const int GaveUp = -1;

    /// <summary>
    /// How many times a search may try a cell before it is given up. Most puzzles need under two hundred and the
    /// hardest known about 25,000. A grid with far too few numbers to be a puzzle could otherwise take minutes. A
    /// puzzle the maker accepts has been counted within this budget, so it always will be.
    /// </summary>
    internal const int MostSearchSteps = 100_000;

    private const int AllDigits = 0b1_1111_1111; // one bit for each of 1 to 9

    /// <summary>The 27 groups that must each hold 1 to 9 once: nine rows, nine columns, nine boxes.</summary>
    internal static IReadOnlyList<int[]> Units { get; } = BuildUnits();

    /// <summary>For each cell, the 20 other cells that share a row, column or box with it.</summary>
    internal static IReadOnlyList<int[]> Peers { get; } = BuildPeers();

    private static int[][] BuildUnits()
    {
        var units = new List<int[]>();
        for (int row = 0; row < Side; row++) units.Add(Enumerable.Range(0, Side).Select(column => row * Side + column).ToArray());
        for (int column = 0; column < Side; column++) units.Add(Enumerable.Range(0, Side).Select(row => row * Side + column).ToArray());
        for (int box = 0; box < Side; box++)
        {
            int top = box / 3 * 3, left = box % 3 * 3;
            units.Add(Enumerable.Range(0, Side).Select(place => (top + place / 3) * Side + left + place % 3).ToArray());
        }
        return units.ToArray();
    }

    private static int[][] BuildPeers() =>
        Enumerable.Range(0, CellCount)
            .Select(cell => Units.Where(unit => unit.Contains(cell)).SelectMany(unit => unit).Where(other => other != cell).Distinct().ToArray())
            .ToArray();

    /// <summary>True if this is not 81 values of 0 to 9, or a digit appears twice in a row, column or box.</summary>
    public static bool BreaksARule(IReadOnlyList<int> grid)
    {
        if (grid.Count != CellCount || grid.Any(value => value < 0 || value > Side)) return true;

        foreach (int[] unit in Units)
        {
            int seen = 0;
            foreach (int cell in unit)
            {
                if (grid[cell] == 0) continue;
                int bit = 1 << (grid[cell] - 1);
                if ((seen & bit) != 0) return true;
                seen |= bit;
            }
        }
        return false;
    }

    /// <summary>
    /// How many ways the grid can be finished, counting no further than <paramref name="stopAt"/>.
    /// <see cref="GaveUp"/> if the grid is so open that the search was given up before it could tell.
    /// </summary>
    public static int CountSolutions(IReadOnlyList<int> grid, int stopAt = 2) => CountSolutions(grid, stopAt, out _);

    /// <param name="steps">How much of the search's budget was used.</param>
    internal static int CountSolutions(IReadOnlyList<int> grid, int stopAt, out int steps)
    {
        steps = 0;
        if (BreaksARule(grid)) return 0;

        int found = 0, left = MostSearchSteps;
        Search(grid.ToArray(), null, ref found, stopAt, null, ref left);
        steps = MostSearchSteps - Math.Max(left, 0);
        return found < stopAt && left < 0 ? GaveUp : found;
    }

    /// <summary>The solution, when there is exactly one. Otherwise null.</summary>
    public static int[]? Solve(IReadOnlyList<int> grid)
    {
        if (BreaksARule(grid)) return null;

        int found = 0, left = MostSearchSteps;
        int[]? first = null;
        Search(grid.ToArray(), null, ref found, 2, solution => first ??= solution, ref left);
        return found == 1 && left >= 0 ? first : null;
    }

    /// <summary>A full valid grid chosen at random.</summary>
    /// <param name="nextRandom">Given n, returns a number from 0 to n - 1.</param>
    public static int[] Fill(Func<int, int> nextRandom)
    {
        int found = 0, left = int.MaxValue; // an empty grid fills almost without going back
        int[]? full = null;
        Search(new int[CellCount], nextRandom, ref found, 1, solution => full = solution, ref left);
        return full!;
    }

    // Fills the emptiest-choice cell first and tries each digit that fits, in order or (with nextRandom) in random order.
    // Stops, with left below zero, once it has been entered more often than the budget allows.
    private static void Search(int[] grid, Func<int, int>? nextRandom, ref int found, int stopAt, Action<int[]>? onSolution, ref int left)
    {
        if (--left < 0) return;

        int best = -1, bestChoices = 0, fewest = int.MaxValue;
        for (int cell = 0; cell < CellCount; cell++)
        {
            if (grid[cell] != 0) continue;

            int choices = Candidates(grid, cell);
            int count = int.PopCount(choices);
            if (count == 0) return; // a cell nothing fits: this branch is dead
            if (count < fewest)
            {
                (best, bestChoices, fewest) = (cell, choices, count);
                if (count == 1) break;
            }
        }

        if (best < 0)
        {
            found++;
            onSolution?.Invoke((int[])grid.Clone());
            return;
        }

        var digits = new List<int>(fewest);
        for (int digit = 1; digit <= Side; digit++)
        {
            if ((bestChoices & (1 << (digit - 1))) != 0) digits.Add(digit);
        }
        if (nextRandom is not null)
        {
            for (int last = digits.Count - 1; last > 0; last--)
            {
                int pick = nextRandom(last + 1);
                (digits[last], digits[pick]) = (digits[pick], digits[last]);
            }
        }

        foreach (int digit in digits)
        {
            grid[best] = digit;
            Search(grid, nextRandom, ref found, stopAt, onSolution, ref left);
            if (found >= stopAt || left < 0) break;
        }
        grid[best] = 0;
    }

    /// <summary>The digits that could go in an empty cell without repeating one in its row, column or box, as a bit mask.</summary>
    internal static int Candidates(IReadOnlyList<int> grid, int cell)
    {
        int used = 0;
        foreach (int peer in Peers[cell])
        {
            if (grid[peer] != 0) used |= 1 << (grid[peer] - 1);
        }
        return AllDigits & ~used;
    }
}
