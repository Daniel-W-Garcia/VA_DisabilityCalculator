using System.Collections.Concurrent;
using System.Diagnostics;
using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuMakerTests
{
    private const int Seeds = 25;

    private static readonly ConcurrentDictionary<(SudokuLevel, int), SudokuPuzzle> Cache = new();

    /// <summary>The puzzle a seed gives at a level. Made once and shared between tests.</summary>
    internal static SudokuPuzzle Made(SudokuLevel level, int seed) =>
        Cache.GetOrAdd((level, seed), key => SudokuMaker.Make(key.Item1, new Random(key.Item2).Next));

    private static IEnumerable<SudokuPuzzle> All(SudokuLevel level) => Enumerable.Range(1, Seeds).Select(seed => Made(level, seed));

    [Theory]
    [InlineData(SudokuLevel.Easy)]
    [InlineData(SudokuLevel.Medium)]
    [InlineData(SudokuLevel.Hard)]
    public void Every_puzzle_has_exactly_one_solution_and_carries_it(SudokuLevel level)
    {
        foreach (SudokuPuzzle puzzle in All(level))
        {
            Assert.Equal(level, puzzle.Level);
            Assert.Equal(1, SudokuSolver.CountSolutions(puzzle.Givens));
            Assert.Equal(SudokuSolver.Solve(puzzle.Givens), puzzle.Solution);
            Assert.DoesNotContain(0, puzzle.Solution);
            Assert.Contains(0, puzzle.Givens);
        }
    }

    [Fact]
    public void An_easy_puzzle_is_finished_by_the_simple_steps_and_has_36_to_40_givens()
    {
        Assert.Equal(36, SudokuMaker.EasyGivens);
        foreach (SudokuPuzzle puzzle in All(SudokuLevel.Easy))
        {
            Assert.Equal(SudokuReasoning.Simple, SudokuGrader.Grade(puzzle.Givens));
            Assert.InRange(puzzle.Givens.Count(value => value != 0), 36, 40);
        }
    }

    [Fact]
    public void A_medium_puzzle_needs_the_next_tier_and_nothing_more()
    {
        foreach (SudokuPuzzle puzzle in All(SudokuLevel.Medium))
        {
            Assert.Equal(SudokuReasoning.NextTier, SudokuGrader.Grade(puzzle.Givens));
        }
    }

    [Fact]
    public void A_hard_puzzle_is_not_finished_by_the_steps_the_grader_knows()
    {
        foreach (SudokuPuzzle puzzle in All(SudokuLevel.Hard))
        {
            Assert.Equal(SudokuReasoning.Beyond, SudokuGrader.Grade(puzzle.Givens));
        }
    }

    [Theory]
    [InlineData(SudokuLevel.Easy)]
    [InlineData(SudokuLevel.Medium)]
    [InlineData(SudokuLevel.Hard)]
    public void The_same_seed_gives_the_same_puzzle_and_other_seeds_give_others(SudokuLevel level)
    {
        SudokuPuzzle again = SudokuMaker.Make(level, new Random(7).Next);

        Assert.Equal(Made(level, 7).Givens, again.Givens);
        Assert.Equal(Made(level, 7).Solution, again.Solution);
        Assert.Equal(Seeds, All(level).Select(puzzle => string.Concat(puzzle.Givens)).Distinct().Count());
    }

    [Fact]
    public void The_givens_are_spread_over_the_grid()
    {
        // No level leaves a whole band of three rows or stack of three columns empty.
        foreach (SudokuLevel level in Enum.GetValues<SudokuLevel>())
        {
            foreach (SudokuPuzzle puzzle in All(level))
            {
                for (int third = 0; third < 3; third++)
                {
                    Assert.Contains(Enumerable.Range(0, 81), cell => cell / 9 / 3 == third && puzzle.Givens[cell] != 0);
                    Assert.Contains(Enumerable.Range(0, 81), cell => cell % 9 / 3 == third && puzzle.Givens[cell] != 0);
                }
            }
        }
    }

    [Theory]
    [InlineData(SudokuLevel.Easy)]
    [InlineData(SudokuLevel.Medium)]
    [InlineData(SudokuLevel.Hard)]
    public void Making_a_puzzle_is_quick(SudokuLevel level)
    {
        SudokuMaker.Make(level, new Random(0).Next); // warm up

        var slowest = TimeSpan.Zero;
        for (int seed = 101; seed <= 100 + Seeds; seed++)
        {
            var watch = Stopwatch.StartNew();
            SudokuMaker.Make(level, new Random(seed).Next);
            if (watch.Elapsed > slowest) slowest = watch.Elapsed;
        }
        Assert.True(slowest < TimeSpan.FromSeconds(3), $"The slowest {level} puzzle took {slowest.TotalMilliseconds:0} ms");
    }
}
