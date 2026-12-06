namespace VACalculatorApp;

/// <summary>
/// Lets one message (an alert or a list to pick from) be on screen at a time, and copes with Android rebuilding the
/// window underneath it: a font-size change drops an open alert without ever answering it.
/// </summary>
public sealed class MessageGate
{
    private int _round;

    /// <summary>A message is on screen. The page takes no other input meanwhile.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The window was rebuilt: whatever message was open is gone and will never be answered.</summary>
    public void Reset()
    {
        _round++;
        IsOpen = false;
    }

    /// <summary>
    /// Shows a message and gives back its answer. Null if another message is already up, or if the window was
    /// rebuilt while this one was.
    /// </summary>
    public async Task<T?> AskAsync<T>(Func<Task<T>> show) where T : struct
    {
        if (IsOpen) return null;

        int round = _round;
        IsOpen = true;
        try
        {
            T answer = await show();
            return round == _round ? answer : null;
        }
        finally
        {
            if (round == _round) IsOpen = false;
        }
    }
}
