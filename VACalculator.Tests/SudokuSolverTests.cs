using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuSolverTests
{
    /// <summary>A grid from 81 characters, row by row; a dot or 0 is an empty cell.</summary>
    internal static int[] Grid(string text) => text.Select(c => c is '.' or '0' ? 0 : c - '0').ToArray();

    internal const string Puzzle = "530070000600195000098000060800060003400803001700020006060000280000419005000080079";
    internal const string Solution = "534678912672195348198342567859761423426853791713924856961537284287419635345286179";

    [Fact]
    public void A_known_puzzle_is_solved()
    {
        Assert.Equal(Grid(Solution), SudokuSolver.Solve(Grid(Puzzle)));
        Assert.Equal(1, SudokuSolver.CountSolutions(Grid(Puzzle)));
    }

    [Fact]
    public void A_finished_grid_is_its_own_solution()
    {
        Assert.Equal(Grid(Solution), SudokuSolver.Solve(Grid(Solution)));
    }

    [Fact]
    public void A_grid_with_too_few_givens_has_more_than_one_solution()
    {
        Assert.Equal(2, SudokuSolver.CountSolutions(new int[81]));
        Assert.Null(SudokuSolver.Solve(new int[81]));
        Assert.True(SudokuSolver.CountSolutions(Grid(Puzzle).Select((value, cell) => cell < 40 ? 0 : value).ToArray()) >= 2);
    }

    [Fact]
    public void Counting_stops_where_it_is_told_to()
    {
        Assert.Equal(1, SudokuSolver.CountSolutions(new int[81], stopAt: 1));
        Assert.Equal(5, SudokuSolver.CountSolutions(new int[81], stopAt: 5));
    }

    [Theory]
    [InlineData(0, 8)]   // same row
    [InlineData(0, 72)]  // same column
    [InlineData(0, 20)]  // same box
    public void A_repeated_digit_means_no_solution(int first, int second)
    {
        var grid = new int[81];
        grid[first] = 7;
        grid[second] = 7;

        Assert.True(SudokuSolver.BreaksARule(grid));
        Assert.Equal(0, SudokuSolver.CountSolutions(grid));
        Assert.Null(SudokuSolver.Solve(grid));
    }

    [Fact]
    public void A_grid_that_breaks_no_rule_can_still_have_no_solution()
    {
        // The last cell of the first row needs a 9, but its column already has one.
        int[] grid = Grid("12345678." + new string('.', 72));
        grid[4 * 9 + 8] = 9;

        Assert.False(SudokuSolver.BreaksARule(grid));
        Assert.Equal(0, SudokuSolver.CountSolutions(grid));
        Assert.Null(SudokuSolver.Solve(grid));
    }

    [Fact]
    public void A_grid_of_the_wrong_size_or_with_a_value_that_is_not_a_digit_breaks_a_rule()
    {
        Assert.True(SudokuSolver.BreaksARule(new int[80]));
        Assert.True(SudokuSolver.BreaksARule(new int[82]));

        var grid = new int[81];
        grid[40] = 10;
        Assert.True(SudokuSolver.BreaksARule(grid));
        grid[40] = -1;
        Assert.True(SudokuSolver.BreaksARule(grid));
        Assert.False(SudokuSolver.BreaksARule(new int[81]));
    }

    /// <summary>Twelve givens that break no rule. Far too few for one solution, and slow to search blindly.</summary>
    internal const string TooOpen = "000000010000004000000000000705301000000090000000000040020000000500000000030400000";

    [Fact]
    public void A_grid_too_open_to_search_is_given_up_on_and_is_not_a_puzzle()
    {
        Task<int> counting = Task.Run(() => SudokuSolver.CountSolutions(Grid(TooOpen)));

        Assert.True(counting.Wait(TimeSpan.FromSeconds(5)), "no answer after 5 seconds");
        Assert.True(counting.Result == SudokuSolver.GaveUp || counting.Result >= 2, $"counted {counting.Result}");
        Assert.Null(SudokuSolver.Solve(Grid(TooOpen)));
        Assert.False(SudokuGrader.FinishesWith(Grid(TooOpen), SudokuReasoning.Beyond));
    }

    [Fact]
    public void Real_puzzles_are_counted_within_the_budget()
    {
        // One of the hardest puzzles published uses about a quarter of it; an ordinary one a tiny part.
        Assert.Equal(1, SudokuSolver.CountSolutions(Grid(SudokuGraderTests.VeryHard), 2, out int steps));
        Assert.InRange(steps, 1, SudokuSolver.MostSearchSteps / 2);
        Assert.Equal(1, SudokuSolver.CountSolutions(Grid(Puzzle), 2, out steps));
        Assert.InRange(steps, 1, SudokuSolver.MostSearchSteps / 100);
        Assert.Equal(Grid(SudokuGraderTests.VeryHard).Length, SudokuSolver.Solve(Grid(SudokuGraderTests.VeryHard))!.Length);
    }

    [Fact]
    public void Every_puzzle_the_maker_gives_can_be_started_as_a_game()
    {
        foreach (SudokuLevel level in Enum.GetValues<SudokuLevel>())
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                SudokuPuzzle puzzle = SudokuMakerTests.Made(level, seed);
                SudokuGame game = SudokuGame.Start(puzzle.Givens, puzzle.Level);
                Assert.NotNull(SudokuGame.TryRestore(game.Save()));
            }
        }
    }

    [Fact]
    public void Solving_does_not_change_the_grid_it_is_given()
    {
        int[] grid = Grid(Puzzle);

        SudokuSolver.Solve(grid);
        SudokuSolver.CountSolutions(grid);

        Assert.Equal(Grid(Puzzle), grid);
    }

    [Fact]
    public void A_random_full_grid_breaks_no_rule_and_differs_from_seed_to_seed()
    {
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 20; seed++)
        {
            int[] grid = SudokuSolver.Fill(new Random(seed).Next);

            Assert.Equal(81, grid.Length);
            Assert.DoesNotContain(0, grid);
            Assert.False(SudokuSolver.BreaksARule(grid));
            seen.Add(string.Concat(grid));
        }
        Assert.Equal(20, seen.Count);
        Assert.Equal(SudokuSolver.Fill(new Random(3).Next), SudokuSolver.Fill(new Random(3).Next));
    }

    [Fact]
    public void Every_cell_has_three_units_and_twenty_peers()
    {
        Assert.Equal(27, SudokuSolver.Units.Count);
        Assert.All(SudokuSolver.Units, unit => Assert.Equal(9, unit.Distinct().Count()));
        for (int cell = 0; cell < 81; cell++)
        {
            Assert.Equal(3, SudokuSolver.Units.Count(unit => unit.Contains(cell)));
            Assert.Equal(20, SudokuSolver.Peers[cell].Distinct().Count());
            Assert.DoesNotContain(cell, SudokuSolver.Peers[cell]);
        }
    }
}
