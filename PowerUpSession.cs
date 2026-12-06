using System.Globalization;

namespace VACalculatorApp;

/// <summary>Where Power Up keeps what it remembers between visits. Text values under text keys.</summary>
public interface IPowerUpStore
{
    string? Get(string key);
    void Set(string key, string value);
}

/// <summary>
/// The Power Up game in progress together with what outlives a single game: the goal the player chose,
/// the best score and the highest tile ever reached. Everything is saved after every change.
/// </summary>
public sealed class PowerUpSession
{
    public const int DefaultGoal = 1024;

    private const string GameKey = "powerup.game";
    private const string GoalKey = "powerup.goal";
    private const string BestScoreKey = "powerup.bestScore";
    private const string BestTileKey = "powerup.bestTile";

    private readonly IPowerUpStore _store;
    private readonly Func<int, int> _nextRandom;

    /// <summary>Continues the saved game, or starts one at the chosen goal if there is none or it cannot be read.</summary>
    /// <param name="nextRandom">Given n, returns a number from 0 to n - 1.</param>
    public PowerUpSession(IPowerUpStore store, Func<int, int> nextRandom)
    {
        _store = store;
        _nextRandom = nextRandom;

        ChosenGoal = StoredNumber(GoalKey) is { } goal && PowerUpGame.Goals.Contains(goal) ? goal : DefaultGoal;
        BestScore = StoredNumber(BestScoreKey) is { } score && score <= PowerUpGame.LargestScore ? score : 0;
        BestTile = StoredNumber(BestTileKey) is { } tile && tile >= 2 && PowerUpGame.IsEmptyOrTile(tile) ? tile : 0;

        Game = PowerUpGame.TryRestore(_store.Get(GameKey), _nextRandom) ?? new PowerUpGame(ChosenGoal, _nextRandom);
        Save();
    }

    public PowerUpGame Game { get; private set; }

    /// <summary>The goal the player picked. A new game starts with it; "keep going" does not change it.</summary>
    public int ChosenGoal { get; private set; }

    public int BestScore { get; private set; }

    /// <summary>The highest tile ever reached.</summary>
    public int BestTile { get; private set; }

    /// <summary>True when starting a new game would throw away progress the player has not been told is over.</summary>
    public bool NewGameNeedsConfirmation => Game.Score > 0 && Game.Status != PowerUpStatus.Lost;

    public bool Slide(SlideDirection direction)
    {
        if (!Game.Slide(direction)) return false;

        Save();
        return true;
    }

    /// <summary>Takes back the last move. The records stay as they are.</summary>
    public bool Undo()
    {
        if (!Game.Undo()) return false;

        Save();
        return true;
    }

    public void KeepGoing()
    {
        Game.KeepGoing();
        Save();
    }

    /// <summary>Sets the goal for this game and for new games. If the board already meets it, the game is won.</summary>
    public void ChooseGoal(int goal)
    {
        Game.SetTarget(goal);
        ChosenGoal = goal;
        Save();
    }

    public void NewGame()
    {
        Game = new PowerUpGame(ChosenGoal, _nextRandom);
        Save();
    }

    private void Save()
    {
        BestScore = Math.Max(BestScore, Game.Score);
        BestTile = Math.Max(BestTile, Game.HighestTile);

        _store.Set(GameKey, Game.Save());
        _store.Set(GoalKey, Number(ChosenGoal));
        _store.Set(BestScoreKey, Number(BestScore));
        _store.Set(BestTileKey, Number(BestTile));
    }

    private int? StoredNumber(string key) =>
        int.TryParse(_store.Get(key), NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : null;

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
