namespace VACalculatorApp;

/// <summary>
/// Looks up compensation for the main screen. Lookups overlap when the user taps quickly, and the
/// database can fail, so this delivers only the answer to the most recent request and turns an
/// error into <see cref="RateNotAvailable"/>. No MAUI or database dependencies, so the test project
/// can compile this file directly. Call it from one thread (the UI thread).
/// </summary>
public sealed class LatestCompensationLookup
{
    /// <summary>Shown on screen as "Rate not available".</summary>
    public const float RateNotAvailable = -1f;

    private readonly Func<Veteran, Task<float>> _lookup;
    private int _latestRequest;

    public LatestCompensationLookup(Func<Veteran, Task<float>> lookup) => _lookup = lookup;

    /// <summary>Marks every lookup still waiting as out of date, for example when the ratings are cleared.</summary>
    public void Supersede() => _latestRequest++;

    /// <summary>
    /// The monthly compensation, <see cref="RateNotAvailable"/> if the lookup failed, or null if a
    /// newer request started while this one was waiting (the caller must then leave the screen alone).
    /// </summary>
    public async Task<float?> GetAsync(Veteran veteran)
    {
        int request = ++_latestRequest;
        float compensation;
        try
        {
            compensation = await _lookup(veteran);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"Compensation lookup failed: {e}");
            compensation = RateNotAvailable;
        }

        return request == _latestRequest ? compensation : null;
    }
}
