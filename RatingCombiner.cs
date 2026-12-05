namespace VACalculatorApp;

/// <summary>
/// Combines disability ratings the way 38 CFR 4.25 does: highest rating first, and a whole number
/// after every step (the values in the regulation's Table I), not a decimal carried to the end.
/// No MAUI or database dependencies, so the test project can compile this file directly.
/// </summary>
public static class RatingCombiner
{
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
}
