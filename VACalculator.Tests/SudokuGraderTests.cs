using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuGraderTests
{
    private static int[] Grid(string text) => SudokuSolverTests.Grid(text);

    /// <summary>A puzzle widely published as one of the hardest; no simple or next-tier step finishes it.</summary>
    internal const string VeryHard = "800000000003600000070090200050007000000045700000100030001000068008500010090000400";

    /// <summary>A full grid with <paramref name="removed"/> cells emptied at random. It may have more than one solution.</summary>
    internal static int[] Loosened(int[] full, int seed, int removed)
    {
        var random = new Random(seed);
        int[] grid = (int[])full.Clone();
        foreach (int cell in Enumerable.Range(0, 81).OrderBy(_ => random.Next()).Take(removed)) grid[cell] = 0;
        return grid;
    }

    [Fact]
    public void A_puzzle_the_simple_steps_finish_grades_simple()
    {
        int[] puzzle = Grid(SudokuSolverTests.Puzzle);

        Assert.Equal(SudokuReasoning.Simple, SudokuGrader.Grade(puzzle));
        Assert.True(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Simple));
        Assert.True(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.NextTier));
        Assert.True(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Beyond));
    }

    [Fact]
    public void A_very_hard_puzzle_grades_beyond()
    {
        int[] puzzle = Grid(VeryHard);

        Assert.Equal(1, SudokuSolver.CountSolutions(puzzle));
        Assert.Equal(SudokuReasoning.Beyond, SudokuGrader.Grade(puzzle));
        Assert.False(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Simple));
        Assert.False(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.NextTier));
        Assert.True(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Beyond));
    }

    // Each of these was found by search and needs the step it is named for: with that step switched off, the
    // rest do not finish it. A separate solver confirmed that the simple steps finish none of them.
    [Theory]
    [InlineData((int)SudokuSteps.LineInBox, "540000009306000700000010008400800020000051000000300060078000000030020001600500000")]
    [InlineData((int)SudokuSteps.BoxInLine, "700054000003000080200006700087015030020700400000000009009100500000400060300000001")]
    [InlineData((int)SudokuSteps.SharedPair, "003900600907800200000002003708003010000020500060400030340000900500009000000280000")]
    [InlineData((int)SudokuSteps.ConfinedPair, "007100020000003000900000500509670001000001086001040000000790300620000008004000000")]
    public void A_puzzle_that_needs_a_next_tier_step_grades_next_tier(int step, string text)
    {
        int[] puzzle = Grid(text);

        Assert.Equal(SudokuReasoning.NextTier, SudokuGrader.Grade(puzzle));
        Assert.False(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Simple));
        Assert.True(SudokuGrader.TrySolve(puzzle, SudokuReasoning.NextTier, out int[] reached));
        Assert.Equal(SudokuSolver.Solve(puzzle), reached);
        Assert.False(SudokuGrader.TrySolve(puzzle, SudokuReasoning.NextTier, out _, SudokuSteps.All & ~(SudokuSteps)step));
    }

    [Fact]
    public void The_simple_steps_reach_the_known_solution()
    {
        Assert.True(SudokuGrader.TrySolve(Grid(SudokuSolverTests.Puzzle), SudokuReasoning.Simple, out int[] reached));
        Assert.Equal(Grid(SudokuSolverTests.Solution), reached);
    }

    [Theory]
    [InlineData(SudokuReasoning.Simple)]
    [InlineData(SudokuReasoning.NextTier)]
    public void Every_number_the_grader_fills_in_is_the_right_one(SudokuReasoning reasoning)
    {
        int finished = 0, stuck = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            int[] full = SudokuSolver.Fill(new Random(seed).Next);
            int[] puzzle = Loosened(full, seed, removed: 38 + seed % 20);

            bool done = SudokuGrader.TrySolve(puzzle, reasoning, out int[] reached);

            for (int cell = 0; cell < 81; cell++)
            {
                if (puzzle[cell] != 0) Assert.Equal(puzzle[cell], reached[cell]);
                if (reached[cell] != 0) Assert.Equal(full[cell], reached[cell]);
            }
            Assert.Equal(done, !reached.Contains(0));
            if (done) finished++; else stuck++;
        }
        Assert.True(finished >= 5, $"only {finished} finished");
        Assert.True(stuck >= 5, $"only {stuck} got stuck");
    }

    [Fact]
    public void A_puzzle_the_grader_finishes_has_exactly_one_solution()
    {
        for (int seed = 1; seed <= 60; seed++)
        {
            int[] puzzle = Loosened(SudokuSolver.Fill(new Random(seed).Next), seed, removed: 40 + seed % 15);

            if (SudokuGrader.FinishesWith(puzzle, SudokuReasoning.NextTier))
            {
                Assert.Equal(1, SudokuSolver.CountSolutions(puzzle));
            }
        }
    }

    [Fact]
    public void What_the_simple_steps_finish_the_next_tier_finishes_too()
    {
        for (int seed = 1; seed <= 60; seed++)
        {
            int[] puzzle = Loosened(SudokuSolver.Fill(new Random(seed).Next), seed, removed: 40 + seed % 15);

            if (SudokuGrader.FinishesWith(puzzle, SudokuReasoning.Simple))
            {
                Assert.True(SudokuGrader.FinishesWith(puzzle, SudokuReasoning.NextTier));
            }
        }
    }

    [Fact]
    public void A_grid_with_more_than_one_solution_or_a_broken_rule_is_not_finished_by_anything()
    {
        var broken = new int[81];
        broken[0] = broken[1] = 4;

        foreach (int[] grid in new[] { new int[81], broken, new int[80] })
        {
            Assert.False(SudokuGrader.FinishesWith(grid, SudokuReasoning.Simple));
            Assert.False(SudokuGrader.FinishesWith(grid, SudokuReasoning.NextTier));
            Assert.False(SudokuGrader.FinishesWith(grid, SudokuReasoning.Beyond));
        }
    }

    [Fact]
    public void Grading_does_not_change_the_grid_it_is_given()
    {
        int[] puzzle = Grid(VeryHard);

        SudokuGrader.Grade(puzzle);
        SudokuGrader.TrySolve(puzzle, SudokuReasoning.NextTier, out int[] reached);

        Assert.Equal(Grid(VeryHard), puzzle);
        Assert.NotSame(puzzle, reached);
    }
}
