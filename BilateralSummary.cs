using System.Globalization;

namespace VACalculatorApp;

/// <summary>
/// The line under the rating chips that tells the user what the bilateral factor did.
/// No MAUI dependencies, so the test project can compile this file directly.
/// </summary>
public static class BilateralSummary
{
    /// <param name="result">What <see cref="RatingCombiner.CombineWithBilateral"/> returned.</param>
    /// <param name="markedCount">How many ratings the user has marked bilateral.</param>
    /// <returns>The text to show, or an empty string when there is nothing to say.</returns>
    public static string Describe(BilateralResult result, int markedCount)
    {
        if (markedCount == 0)
        {
            return "";
        }

        if (!result.FactorApplied)
        {
            return result.LeftOut.Count > 0
                ? "Bilateral factor not applied: your rating is higher without it"
                : "Mark at least two ratings to apply the bilateral factor";
        }

        // 10 percent of the group's value, always with a decimal point whatever the phone's language is
        string added = (result.GroupCombined / 10m).ToString("0.#", CultureInfo.InvariantCulture);
        string sum = $"Bilateral factor: {result.GroupCombined} + {added} = {result.GroupWithFactor}";

        if (result.LeftOut.Count == 0)
        {
            return sum;
        }

        string leftOut = string.Join(", ", result.LeftOut.OrderByDescending(r => r).Select(r => $"{r}%"));
        return $"{sum}. Combined separately because that gives a higher rating: {leftOut}";
    }
}
