namespace VACalculatorApp;

/// <summary>A puzzle: the cells that start filled, its one solution, and the level it was made for.</summary>
public sealed record SudokuPuzzle(int[] Givens, int[] Solution, SudokuLevel Level);

/// <summary>
/// Makes puzzles. A full grid is built at random, then numbers are taken away one at a time, in random order, for as
/// long as the puzzle stays within its level. Every puzzle has exactly one solution.
/// </summary>
public static class SudokuMaker
{
    /// <summary>An Easy puzzle starts with at least this many numbers.</summary>
    public const int EasyGivens = 36;

    private const int MostEasyGivens = 40;

    /// <param name="nextRandom">Given n, returns a number from 0 to n - 1.</param>
    public static SudokuPuzzle Make(SudokuLevel level, Func<int, int> nextRandom)
    {
        while (true)
        {
            int[] solution = SudokuSolver.Fill(nextRandom);
            int[]? givens = level switch
            {
                SudokuLevel.Easy => Easy(solution, nextRandom),
                SudokuLevel.Medium => Medium(solution, nextRandom),
                _ => Hard(solution, nextRandom),
            };

            // A grid that did not give a puzzle of this level is dropped and another is tried.
            if (givens is not null) return new SudokuPuzzle(givens, solution, level);
        }
    }

    // Numbers come off while the simple steps still finish the puzzle, down to 36 to 40 left.
    private static int[]? Easy(int[] solution, Func<int, int> nextRandom)
    {
        int[] grid = (int[])solution.Clone();
        int left = grid.Length;
        int target = EasyGivens + nextRandom(MostEasyGivens - EasyGivens + 1);

        foreach (int cell in InRandomOrder(nextRandom))
        {
            if (left == target) break;

            int was = grid[cell];
            grid[cell] = 0;
            if (SudokuGrader.FinishesWith(grid, SudokuReasoning.Simple)) left--;
            else grid[cell] = was;
        }
        return left <= MostEasyGivens ? grid : null;
    }

    // Numbers come off until the simple steps no longer finish the puzzle but the next tier still does.
    private static int[]? Medium(int[] solution, Func<int, int> nextRandom)
    {
        int[] grid = (int[])solution.Clone();

        foreach (int cell in InRandomOrder(nextRandom))
        {
            int was = grid[cell];
            grid[cell] = 0;
            if (SudokuGrader.FinishesWith(grid, SudokuReasoning.Simple)) continue;
            if (SudokuGrader.FinishesWith(grid, SudokuReasoning.NextTier)) return grid;
            grid[cell] = was;
        }
        return null;
    }

    // Numbers come off, keeping one solution, until the steps the grader knows no longer finish the puzzle.
    private static int[]? Hard(int[] solution, Func<int, int> nextRandom)
    {
        int[] grid = (int[])solution.Clone();

        foreach (int cell in InRandomOrder(nextRandom))
        {
            int was = grid[cell];
            grid[cell] = 0;
            if (SudokuGrader.FinishesWith(grid, SudokuReasoning.NextTier)) continue;
            if (SudokuSolver.CountSolutions(grid) == 1) return grid;
            grid[cell] = was;
        }
        return null;
    }

    private static int[] InRandomOrder(Func<int, int> nextRandom)
    {
        int[] cells = Enumerable.Range(0, SudokuSolver.CellCount).ToArray();
        for (int last = cells.Length - 1; last > 0; last--)
        {
            int pick = nextRandom(last + 1);
            (cells[last], cells[pick]) = (cells[pick], cells[last]);
        }
        return cells;
    }
}
