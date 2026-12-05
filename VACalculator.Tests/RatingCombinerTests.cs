using VACalculatorApp;

namespace VACalculator.Tests;

public class RatingCombinerTests
{
    [Theory]
    // 38 CFR 4.25 worked examples
    [InlineData(new[] { 60, 40, 20 }, 81)]
    [InlineData(new[] { 60, 40 }, 76)]
    [InlineData(new[] { 50, 30 }, 65)]
    [InlineData(new[] { 40, 20 }, 52)]
    // cases the old decimal-carrying math got wrong
    [InlineData(new[] { 60, 30, 10 }, 75)]
    [InlineData(new[] { 90, 40, 10 }, 95)]
    [InlineData(new[] { 30, 20, 10, 10 }, 55)]
    [InlineData(new[] { 90, 20, 10 }, 93)]
    [InlineData(new[] { 90, 30, 20, 10 }, 95)] // the Play reviewer's case
    // the order ratings are entered in does not matter
    [InlineData(new[] { 10, 60, 30 }, 75)]
    [InlineData(new[] { 20, 40, 60 }, 81)]
    // with four or more ratings the order they are combined in changes the result, so these fail if the sort is lost
    [InlineData(new[] { 10, 10, 30, 90 }, 95)]
    [InlineData(new[] { 20, 20, 20, 50 }, 74)]
    [InlineData(new[] { 50, 20, 20, 20 }, 74)]
    // edges
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 70 }, 70)]
    [InlineData(new[] { 100 }, 100)]
    [InlineData(new[] { 100, 50 }, 100)]
    [InlineData(new[] { 90, 90, 90, 90 }, 100)]
    [InlineData(new[] { 0, 30 }, 30)]
    public void Combine_matches_the_regulation(int[] ratings, int expected)
        => Assert.Equal(expected, RatingCombiner.Combine(ratings));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(52, 50)]
    [InlineData(65, 70)]
    [InlineData(74, 70)]
    [InlineData(75, 80)]
    [InlineData(81, 80)]
    [InlineData(94, 90)]
    [InlineData(95, 100)]
    [InlineData(100, 100)]
    public void ToFinalRating_rounds_to_nearest_ten_with_fives_up(int combined, int expected)
        => Assert.Equal(expected, RatingCombiner.ToFinalRating(combined));

    [Theory]
    [InlineData(-10)]
    [InlineData(101)]
    public void Combine_rejects_ratings_outside_0_to_100(int bad)
        => Assert.Throws<ArgumentOutOfRangeException>(() => RatingCombiner.Combine(new[] { 50, bad }));

    [Fact]
    public void Twenty_ten_percent_ratings_stay_at_or_below_100()
        => Assert.InRange(RatingCombiner.Combine(Enumerable.Repeat(10, 20)), 0, 100);

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(100, true)]
    [InlineData(-10, false)]
    [InlineData(101, false)]
    [InlineData(110, false)]
    public void IsValidRating_accepts_only_0_to_100(int rating, bool expected)
    {
        Assert.Equal(expected, RatingCombiner.IsValidRating(rating));
    }
}
