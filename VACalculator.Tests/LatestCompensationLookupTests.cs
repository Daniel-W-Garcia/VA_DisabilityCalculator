using VACalculatorApp;

namespace VACalculator.Tests;

public class LatestCompensationLookupTests
{
    private static readonly Veteran AnyVeteran = new() { DisabilityPercentage = 80 };

    [Fact]
    public async Task A_single_lookup_returns_its_compensation()
    {
        var lookup = new LatestCompensationLookup(_ => Task.FromResult(2177.83f));

        Assert.Equal(2177.83f, await lookup.GetAsync(AnyVeteran));
    }

    [Fact]
    public async Task A_lookup_that_finishes_after_a_newer_one_is_discarded()
    {
        var pending = new Queue<TaskCompletionSource<float>>();
        var lookup = new LatestCompensationLookup(_ =>
        {
            var source = new TaskCompletionSource<float>();
            pending.Enqueue(source);
            return source.Task;
        });

        Task<float?> older = lookup.GetAsync(AnyVeteran);
        Task<float?> newer = lookup.GetAsync(AnyVeteran);
        var olderSource = pending.Dequeue();
        var newerSource = pending.Dequeue();

        newerSource.SetResult(2447.34f);
        olderSource.SetResult(2177.83f);

        Assert.Equal(2447.34f, await newer);
        Assert.Null(await older);
    }

    [Fact]
    public async Task A_lookup_still_waiting_when_the_ratings_are_cleared_is_discarded()
    {
        var source = new TaskCompletionSource<float>();
        var lookup = new LatestCompensationLookup(_ => source.Task);

        Task<float?> waiting = lookup.GetAsync(AnyVeteran);
        lookup.Supersede();
        source.SetResult(2177.83f);

        Assert.Null(await waiting);
    }

    [Fact]
    public async Task A_lookup_that_fails_returns_rate_not_available()
    {
        var lookup = new LatestCompensationLookup(_ => Task.FromException<float>(new IOException("database unreadable")));

        Assert.Equal(LatestCompensationLookup.RateNotAvailable, await lookup.GetAsync(AnyVeteran));
    }

    [Fact]
    public async Task A_lookup_that_throws_before_it_starts_returns_rate_not_available()
    {
        var lookup = new LatestCompensationLookup(_ => throw new InvalidOperationException("no database"));

        Assert.Equal(LatestCompensationLookup.RateNotAvailable, await lookup.GetAsync(AnyVeteran));
    }

    [Fact]
    public async Task A_failed_lookup_that_was_superseded_is_discarded()
    {
        var source = new TaskCompletionSource<float>();
        var lookup = new LatestCompensationLookup(_ => source.Task);

        Task<float?> waiting = lookup.GetAsync(AnyVeteran);
        lookup.Supersede();
        source.SetException(new IOException("database unreadable"));

        Assert.Null(await waiting);
    }

    [Fact]
    public void Rate_not_available_is_negative_so_the_screen_shows_the_not_available_text()
    {
        Assert.True(LatestCompensationLookup.RateNotAvailable < 0);
    }
}
