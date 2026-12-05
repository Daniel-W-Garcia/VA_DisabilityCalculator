using System.Globalization;
using VACalculatorApp;

namespace VACalculator.Tests;

public class BilateralSummaryTests
{
    private static string Describe(int[] other, int[] bilateral)
        => BilateralSummary.Describe(RatingCombiner.CombineWithBilateral(other, bilateral), bilateral.Length);

    [Fact]
    public void Nothing_marked_says_nothing()
        => Assert.Equal("", Describe([60, 30], []));

    [Fact]
    public void One_marked_rating_asks_for_a_second()
        => Assert.Equal("Mark at least two ratings to apply the bilateral factor", Describe([60, 20], [10]));

    [Theory]
    [InlineData(new[] { 60, 20 }, new[] { 10, 10 }, "Bilateral factor: 19 + 1.9 = 21")]   // the regulation's example
    [InlineData(new int[0], new[] { 30, 30, 20, 10 }, "Bilateral factor: 65 + 6.5 = 72")] // a half rounds up
    [InlineData(new int[0], new[] { 50, 20 }, "Bilateral factor: 60 + 6 = 66")]           // no ".0" on a whole number
    public void An_applied_factor_shows_its_sum(int[] other, int[] bilateral, string expected)
        => Assert.Equal(expected, Describe(other, bilateral));

    [Fact]
    public void Ratings_left_out_under_paragraph_d_are_named()
        => Assert.Equal(
            "Bilateral factor: 37 + 3.7 = 41. Combined separately because that gives a higher rating: 10%",
            Describe([40, 20], [30, 10, 10]));

    [Fact]
    public void Several_ratings_left_out_are_listed_highest_first()
    {
        var result = new BilateralResult(95, true, 19, 21, [10, 10], [30, 20]);

        Assert.Equal(
            "Bilateral factor: 19 + 1.9 = 21. Combined separately because that gives a higher rating: 30%, 20%",
            BilateralSummary.Describe(result, 4));
    }

    [Fact]
    public void A_factor_dropped_under_paragraph_d_says_so()
        => Assert.Equal("Bilateral factor not applied: your rating is higher without it", Describe([93], [10, 10]));

    [Fact]
    public void The_decimal_point_does_not_follow_the_phones_language()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("Bilateral factor: 19 + 1.9 = 21", Describe([60, 20], [10, 10]));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
