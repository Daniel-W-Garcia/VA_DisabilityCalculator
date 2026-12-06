namespace VACalculatorApp;

/// <summary>Where a game keeps what it remembers between visits. Text values under text keys.</summary>
public interface IGameStore
{
    string? Get(string key);
    void Set(string key, string value);
}
