namespace VACalculatorApp;

/// <summary>Keeps a game's values in the app's own preferences on the phone. Needs no permission.</summary>
public sealed class PreferencesGameStore : IGameStore
{
    public string? Get(string key) => Preferences.Default.Get<string?>(key, null);

    public void Set(string key, string value) => Preferences.Default.Set(key, value);
}
