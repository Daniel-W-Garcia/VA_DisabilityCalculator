using VACalculatorApp;

namespace VACalculator.Tests;

public class MessageGateTests
{
    [Fact]
    public async Task A_message_gives_back_its_answer_and_the_gate_closes_behind_it()
    {
        var gate = new MessageGate();
        Assert.False(gate.IsOpen);

        bool? answer = await gate.AskAsync(() => Task.FromResult(true));

        Assert.True(answer);
        Assert.False(gate.IsOpen);
    }

    [Fact]
    public async Task Only_one_message_is_up_at_a_time()
    {
        var gate = new MessageGate();
        var first = new TaskCompletionSource<int>();
        Task<int?> asking = gate.AskAsync(() => first.Task);
        Assert.True(gate.IsOpen);

        bool shown = false;
        int? second = await gate.AskAsync(() => { shown = true; return Task.FromResult(2); });

        Assert.Null(second);
        Assert.False(shown);
        first.SetResult(1);
        Assert.Equal(1, await asking);
        Assert.False(gate.IsOpen);
    }

    [Fact]
    public async Task A_message_lost_when_the_window_is_rebuilt_has_no_answer_and_does_not_block_the_next()
    {
        var gate = new MessageGate();
        var lost = new TaskCompletionSource<bool>();
        Task<bool?> asking = gate.AskAsync(() => lost.Task);

        gate.Reset();
        Assert.False(gate.IsOpen);

        var next = new TaskCompletionSource<bool>();
        Task<bool?> askingAgain = gate.AskAsync(() => next.Task);
        Assert.True(gate.IsOpen);

        lost.SetResult(true); // the old message's task finishing late changes nothing
        Assert.Null(await asking);
        Assert.True(gate.IsOpen);

        next.SetResult(false);
        Assert.False(await askingAgain);
        Assert.False(gate.IsOpen);
    }

    [Fact]
    public async Task A_message_that_fails_to_show_leaves_the_gate_closed()
    {
        var gate = new MessageGate();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            gate.AskAsync<bool>(() => throw new InvalidOperationException()));

        Assert.False(gate.IsOpen);
        Assert.Equal(7, await gate.AskAsync(() => Task.FromResult(7)));
    }
}
