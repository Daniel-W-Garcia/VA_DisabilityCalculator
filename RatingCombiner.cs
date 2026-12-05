namespace VACalculatorApp;

/// <summary>
/// Combines disability ratings the way 38 CFR 4.25 does: highest rating first, and a whole number
/// after every step (the values in the regulation's Table I), not a decimal carried to the end.
/// No MAUI or database dependencies, so the test project can compile this file directly.
/// </summary>
public static class RatingCombiner
{
    /// <summary>The lowest rating VA pays for. 38 CFR 4.26(c) needs a compensable rating on each side.</summary>
    private const int LowestCompensableRating = 10;

    /// <summary>A single disability rating is a percentage from 0 to 100.</summary>
    public static bool IsValidRating(int rating) => rating >= 0 && rating <= 100;

    /// <summary>The combined value before it is converted to a multiple of 10 (for example 75).</summary>
    public static int Combine(IEnumerable<int> ratings)
    {
        var sorted = ratings.OrderByDescending(r => r).ToList();

        foreach (int rating in sorted)
        {
            if (!IsValidRating(rating))
                throw new ArgumentOutOfRangeException(nameof(ratings), rating, "A disability rating must be between 0 and 100.");
        }

        int combined = 0;
        foreach (int rating in sorted)
        {
            // rating percent of the remaining efficiency, rounded half up to a whole number
            combined += ((100 - combined) * rating + 50) / 100;
        }

        return Math.Min(combined, 100);
    }

    /// <summary>The awarded rating: nearest multiple of 10, with values ending in 5 going up (65 becomes 70).</summary>
    public static int ToFinalRating(int combined)
    {
        return Math.Min((combined + 5) / 10 * 10, 100);
    }

    /// <summary>
    /// Combines ratings where some are bilateral (both arms, both legs or paired skeletal muscles),
    /// the way 38 CFR 4.26 does: the bilateral ratings are combined, 10 percent of that value is added
    /// (not combined) and rounded to a whole number, and the result counts as one rating among the others.
    /// Under paragraph (d), bilateral ratings are left out of that calculation when doing so gives a
    /// higher final rating. With fewer than two bilateral ratings of 10 or more there is no factor.
    /// </summary>
    public static BilateralResult CombineWithBilateral(IEnumerable<int> otherRatings, IEnumerable<int> bilateralRatings)
    {
        var others = otherRatings.ToList();
        var marked = bilateralRatings.ToList();

        foreach (int rating in others.Concat(marked))
        {
            if (!IsValidRating(rating))
                throw new ArgumentOutOfRangeException(nameof(otherRatings), rating, "A disability rating must be between 0 and 100.");
        }

        var eligible = marked.Where(r => r >= LowestCompensableRating).OrderByDescending(r => r).ToList();
        others.AddRange(marked.Where(r => r < LowestCompensableRating));

        if (eligible.Count < 2)
        {
            return new BilateralResult(Combine(others.Concat(eligible)), false, 0, 0, [], []);
        }

        BilateralResult allInGroup = Arrange(others, eligible, []);
        int finalWithAllInGroup = ToFinalRating(allInGroup.Combined);

        // Nothing beats 100, so there is nothing to search for. This also keeps the search below small:
        // it only runs when the ratings are few enough to combine to less than 100.
        if (finalWithAllInGroup == 100) return allInGroup;

        // 4.26(d): another arrangement is used only if it raises the final rating.
        BilateralResult? better = null;
        foreach (var (inGroup, leftOut) in OtherArrangements(eligible))
        {
            BilateralResult candidate = Arrange(others, inGroup, leftOut);
            if (ToFinalRating(candidate.Combined) <= finalWithAllInGroup) continue;
            if (better is null || IsPreferred(candidate, better)) better = candidate;
        }

        return better ?? allInGroup;
    }

    private static BilateralResult Arrange(List<int> others, List<int> inGroup, List<int> leftOut)
    {
        if (inGroup.Count == 0)
        {
            return new BilateralResult(Combine(others.Concat(leftOut)), false, 0, 0, [], leftOut);
        }

        int groupCombined = Combine(inGroup);
        // 10 percent added, rounded half up to a whole number, never more than 100
        int groupWithFactor = Math.Min((groupCombined * 11 + 5) / 10, 100);
        int combined = Combine(others.Concat(leftOut).Append(groupWithFactor));
        return new BilateralResult(combined, true, groupCombined, groupWithFactor, inGroup, leftOut);
    }

    /// <summary>Higher final rating first, then more ratings kept in the group, then the higher combined value.</summary>
    private static bool IsPreferred(BilateralResult candidate, BilateralResult current)
    {
        int finalDifference = ToFinalRating(candidate.Combined) - ToFinalRating(current.Combined);
        if (finalDifference != 0) return finalDifference > 0;
        if (candidate.InGroup.Count != current.InGroup.Count) return candidate.InGroup.Count > current.InGroup.Count;
        return candidate.Combined > current.Combined;
    }

    /// <summary>
    /// Every way of keeping at least two of the bilateral ratings in the group, or none, other than
    /// keeping all of them. Equal ratings are interchangeable, so this walks how many of each distinct
    /// rating stay in the group instead of every subset.
    /// </summary>
    private static IEnumerable<(List<int> InGroup, List<int> LeftOut)> OtherArrangements(List<int> eligible)
    {
        var distinct = eligible.GroupBy(r => r).OrderByDescending(g => g.Key).Select(g => (Rating: g.Key, Count: g.Count())).ToList();
        var kept = new int[distinct.Count];

        while (true)
        {
            int keptTotal = kept.Sum();
            if (keptTotal != 1 && keptTotal != eligible.Count)
            {
                var inGroup = new List<int>();
                var leftOut = new List<int>();
                for (int i = 0; i < distinct.Count; i++)
                {
                    inGroup.AddRange(Enumerable.Repeat(distinct[i].Rating, kept[i]));
                    leftOut.AddRange(Enumerable.Repeat(distinct[i].Rating, distinct[i].Count - kept[i]));
                }

                yield return (inGroup, leftOut);
            }

            // next combination of counts, like an odometer
            int position = 0;
            while (position < kept.Length && kept[position] == distinct[position].Count)
            {
                kept[position] = 0;
                position++;
            }

            if (position == kept.Length) yield break;
            kept[position]++;
        }
    }
}

/// <summary>The outcome of <see cref="RatingCombiner.CombineWithBilateral"/>.</summary>
/// <param name="Combined">The combined value, a whole number from 0 to 100, before it is converted to a multiple of 10.</param>
/// <param name="FactorApplied">Whether the bilateral factor was added.</param>
/// <param name="GroupCombined">The bilateral group's combined value before the 10 percent (for example 19); 0 when no factor was applied.</param>
/// <param name="GroupWithFactor">The group's value after the 10 percent, as a whole number (for example 21); 0 when no factor was applied.</param>
/// <param name="InGroup">The bilateral ratings the factor was applied to, highest first.</param>
/// <param name="LeftOut">Bilateral ratings that 38 CFR 4.26(d) combined separately because that gives a higher final rating, highest first.</param>
public sealed record BilateralResult(
    int Combined,
    bool FactorApplied,
    int GroupCombined,
    int GroupWithFactor,
    IReadOnlyList<int> InGroup,
    IReadOnlyList<int> LeftOut);
