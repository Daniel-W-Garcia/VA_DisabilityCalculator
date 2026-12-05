using System.Diagnostics;
using VACalculatorApp;

namespace VACalculator.Tests;

/// <summary>38 CFR 4.26. Expected values come from the regulation, the Federal Register (88 FR 22914) and VA decisions.</summary>
public class BilateralTests
{
    private static BilateralResult Bilateral(int[] other, int[] bilateral) => RatingCombiner.CombineWithBilateral(other, bilateral);

    [Fact]
    public void The_regulations_example_gives_74_and_a_70_percent_rating()
    {
        var result = Bilateral([60, 20], [10, 10]);

        Assert.Equal(74, result.Combined);
        Assert.True(result.FactorApplied);
        Assert.Equal(19, result.GroupCombined);
        Assert.Equal(21, result.GroupWithFactor);
        Assert.Equal([10, 10], result.InGroup);
        Assert.Empty(result.LeftOut);
        Assert.Equal(70, RatingCombiner.ToFinalRating(result.Combined));
    }

    [Fact]
    public void The_group_takes_its_place_by_severity()
    {
        // 20 and 20 become 40, which outranks the 30: 40 with 30 is 58 (30 with 40 would also be 58, 30 with 36 would be 55).
        Assert.Equal(58, Bilateral([30], [20, 20]).Combined);
    }

    [Theory]
    [InlineData(new[] { 20, 20 }, 36, 40)]             // BVA 1808984: 36 + 3.6 = 39.6
    [InlineData(new[] { 10, 10, 10 }, 27, 30)]         // BVA 1519449: 27 + 2.7 = 29.7
    [InlineData(new[] { 10, 10, 10, 10, 10 }, 41, 45)] // BVA 1312955: 41 + 4.1 = 45.1
    [InlineData(new[] { 20, 10 }, 28, 31)]             // 88 FR 22915: 28 + 2.8 = 30.8
    [InlineData(new[] { 20, 20, 10, 10 }, 48, 53)]     // BVA 0815809, 4.26(b): both hands and both feet, one group
    public void Group_values_match_VAs_worked_examples(int[] bilateral, int groupCombined, int groupWithFactor)
    {
        var result = Bilateral([], bilateral);

        Assert.True(result.FactorApplied);
        Assert.Equal(groupCombined, result.GroupCombined);
        Assert.Equal(groupWithFactor, result.GroupWithFactor);
        Assert.Equal(groupWithFactor, result.Combined);
    }

    [Fact]
    public void One_marked_rating_gets_no_factor()
    {
        var result = Bilateral([60, 20], [10]);

        Assert.Equal(71, result.Combined);
        Assert.False(result.FactorApplied);
        Assert.Empty(result.InGroup);
        Assert.Empty(result.LeftOut);
        Assert.Equal(0, result.GroupCombined);
        Assert.Equal(0, result.GroupWithFactor);
    }

    [Theory]
    [InlineData(new[] { 60, 40, 20 })]
    [InlineData(new[] { 90, 20, 10, 30 })]
    [InlineData(new int[0])]
    [InlineData(new[] { 100, 50 })]
    public void With_nothing_marked_the_result_is_the_ordinary_combined_value(int[] ratings)
    {
        var result = Bilateral(ratings, []);

        Assert.Equal(RatingCombiner.Combine(ratings), result.Combined);
        Assert.False(result.FactorApplied);
    }

    [Theory]
    [InlineData(new[] { 20, 60 }, new[] { 10, 10 }, new[] { 60, 20 }, new[] { 10, 10 })]
    [InlineData(new[] { 40, 20 }, new[] { 10, 30, 10 }, new[] { 20, 40 }, new[] { 10, 10, 30 })]
    public void The_order_ratings_are_entered_in_does_not_matter(int[] otherA, int[] bilateralA, int[] otherB, int[] bilateralB)
    {
        var a = Bilateral(otherA, bilateralA);
        var b = Bilateral(otherB, bilateralB);

        Assert.Equal(a.Combined, b.Combined);
        Assert.Equal(a.InGroup, b.InGroup);
        Assert.Equal(a.LeftOut, b.LeftOut);
    }

    [Theory]
    [InlineData(93, new[] { 10, 10 })] // 88 FR 22915: 94 with the factor (90%), 95 without (100%)
    [InlineData(92, new[] { 20, 10 })] // 88 FR 22915: 94 with the factor (31), 95 without
    public void The_factor_is_dropped_when_the_final_rating_is_higher_without_it(int other, int[] bilateral)
    {
        var result = Bilateral([other], bilateral);

        Assert.Equal(95, result.Combined);
        Assert.False(result.FactorApplied);
        Assert.Empty(result.InGroup);
        Assert.Equal(bilateral, result.LeftOut);
    }

    [Fact]
    public void Only_some_ratings_are_left_out_when_that_gives_the_highest_final_rating()
    {
        // All three in the group: 74 (70%). None: 72 (70%). 30 and 10 in the group, the other 10 separate: 75 (80%).
        var result = Bilateral([40, 20], [30, 10, 10]);

        Assert.Equal(75, result.Combined);
        Assert.True(result.FactorApplied);
        Assert.Equal([30, 10], result.InGroup);
        Assert.Equal([10], result.LeftOut);
        Assert.Equal(37, result.GroupCombined);
        Assert.Equal(41, result.GroupWithFactor);
    }

    [Fact]
    public void Nothing_is_left_out_when_the_final_rating_would_not_rise()
    {
        // Leaving one 10 out would give 69 instead of 68, but both are a 70% rating, so 4.26(d) does not apply.
        var result = Bilateral([40], [30, 10, 10]);

        Assert.Equal(68, result.Combined);
        Assert.Equal([30, 10, 10], result.InGroup);
        Assert.Empty(result.LeftOut);
        Assert.Equal(43, result.GroupCombined);
        Assert.Equal(47, result.GroupWithFactor);
    }

    [Fact]
    public void A_half_rounds_up_when_the_ten_percent_is_added()
    {
        // 50 with 10 is 55; 55 + 5.5 = 60.5, used as 61. With the other 10: 65.
        var result = Bilateral([10], [50, 10]);

        Assert.Equal(55, result.GroupCombined);
        Assert.Equal(61, result.GroupWithFactor);
        Assert.Equal(65, result.Combined);
    }

    [Fact]
    public void A_group_value_that_would_pass_100_is_capped()
    {
        var result = Bilateral([], [90, 90]);

        Assert.Equal(99, result.GroupCombined);
        Assert.Equal(100, result.GroupWithFactor);
        Assert.Equal(100, result.Combined);
        Assert.Equal(100, Bilateral([], [100, 100]).Combined);
    }

    [Fact]
    public void A_zero_rating_marked_bilateral_does_not_count_toward_the_two_needed()
    {
        var result = Bilateral([50], [10, 0]);

        Assert.Equal(55, result.Combined);
        Assert.False(result.FactorApplied);
    }

    [Fact]
    public void Many_marked_ratings_are_answered_at_once()
    {
        var watch = Stopwatch.StartNew();
        var result = Bilateral([], Enumerable.Repeat(10, 24).ToArray());
        watch.Stop();

        Assert.Equal(100, result.Combined);
        Assert.True(result.FactorApplied);
        Assert.True(watch.ElapsedMilliseconds < 1000, $"took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Many_different_marked_ratings_are_answered_at_once()
    {
        // Four of each rating from 10 to 100: the number of ways to leave ratings out grows with every distinct value.
        int[] marked = Enumerable.Range(1, 10).SelectMany(tens => Enumerable.Repeat(tens * 10, 4)).ToArray();

        var watch = Stopwatch.StartNew();
        var result = Bilateral([], marked);
        watch.Stop();

        Assert.Equal(100, result.Combined);
        Assert.True(result.FactorApplied);
        Assert.True(watch.ElapsedMilliseconds < 1000, $"took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void When_several_ways_reach_the_highest_rating_the_one_keeping_the_most_ratings_in_the_group_is_used()
    {
        // All three in the group: 94 (90%). None in the group: 96 (100%). 30 and 10 in the group: 95 (100%).
        // Both of the last two reach 100%, so the factor stays on as many ratings as possible.
        var result = Bilateral([80, 40, 20], [30, 10, 10]);

        Assert.Equal(95, result.Combined);
        Assert.True(result.FactorApplied);
        Assert.Equal([30, 10], result.InGroup);
        Assert.Equal([10], result.LeftOut);
    }

    [Fact]
    public void Ratings_outside_0_to_100_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Bilateral([50], [110]));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bilateral([-10], [10, 10]));
    }
}
