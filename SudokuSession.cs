using System.Globalization;

namespace VACalculatorApp;

/// <summary>
/// The Sudoku puzzle in progress together with what outlives a single puzzle: the level last chosen, whether the
/// timer is shown, and the best time for each level. Every change to the puzzle is saved as it is made.
/// </summary>
public sealed class SudokuSession
{
    private const string GameKey = "sudoku.game";
    private const string LevelKey = "sudoku.level";
    private const string ShowTimerKey = "sudoku.showTimer";
    private static readonly string[] BestKeys = ["sudoku.best.easy", "sudoku.best.medium", "sudoku.best.hard"];

    private readonly IGameStore _store;
    private readonly TimeSpan?[] _best = new TimeSpan?[BestKeys.Length];

    /// <summary>Reads what was saved. Anything that makes no sense falls back to its default; a game that cannot be read is dropped.</summary>
    public SudokuSession(IGameStore store)
    {
        _store = store;

        string? level = store.Get(LevelKey);
        Level = level is "0" or "1" or "2" ? (SudokuLevel)(level[0] - '0') : SudokuLevel.Easy;
        ShowTimer = store.Get(ShowTimerKey) == "1";

        for (int index = 0; index < BestKeys.Length; index++)
        {
            string? best = store.Get(BestKeys[index]);
            if (best is { Length: > 0 and <= 6 }
                && int.TryParse(best, NumberStyles.None, CultureInfo.InvariantCulture, out int seconds)
                && seconds <= SudokuGame.LongestTime.TotalSeconds)
            {
                _best[index] = TimeSpan.FromSeconds(seconds);
            }
        }

        Game = SudokuGame.TryRestore(store.Get(GameKey));
    }

    /// <summary>The puzzle in progress or last solved. Null until one is started.</summary>
    public SudokuGame? Game { get; private set; }

    /// <summary>The level last chosen. Easy the first time.</summary>
    public SudokuLevel Level { get; private set; }

    /// <summary>Whether the time is on screen. The time is counted either way.</summary>
    public bool ShowTimer { get; private set; }

    public TimeSpan? BestTime(SudokuLevel level) => _best[(int)level];

    public void SetShowTimer(bool show)
    {
        ShowTimer = show;
        Save();
    }

    /// <summary>Starts a new puzzle in place of the current one, and remembers its level.</summary>
    public void Start(SudokuPuzzle puzzle)
    {
        Game = SudokuGame.Start(puzzle.Givens, puzzle.Level);
        Level = puzzle.Level;
        Save();
    }

    public SudokuChange Place(int cell, int digit) => After(Game?.Place(cell, digit));

    public SudokuChange Erase(int cell) => After(Game?.Erase(cell));

    public SudokuChange ToggleNote(int cell, int digit) => After(Game?.ToggleNote(cell, digit));

    public SudokuChange Undo() => After(Game?.Undo());

    /// <summary>Counts time spent on the puzzle. It is written to the phone with the next change or <see cref="Save"/>.</summary>
    public void AddTime(TimeSpan time) => Game?.AddTime(time);

    /// <summary>The player has answered the "solved" message, so it is not shown again.</summary>
    public void AnswerSolved()
    {
        Game?.MarkSolvedAnswered();
        Save();
    }

    public void Save()
    {
        if (Game is not null) _store.Set(GameKey, Game.Save());
        _store.Set(LevelKey, ((int)Level).ToString(CultureInfo.InvariantCulture));
        _store.Set(ShowTimerKey, ShowTimer ? "1" : "0");
        for (int index = 0; index < BestKeys.Length; index++)
        {
            if (_best[index] is { } best) _store.Set(BestKeys[index], ((long)best.TotalSeconds).ToString(CultureInfo.InvariantCulture));
        }
    }

    private SudokuChange After(SudokuChange? change)
    {
        if (change is null or SudokuChange.Nothing) return SudokuChange.Nothing;

        if (change == SudokuChange.Solved)
        {
            // Times are shown in whole seconds, so they are compared in whole seconds: a tie is not a new best.
            TimeSpan time = TimeSpan.FromSeconds(Math.Floor(Game!.Elapsed.TotalSeconds));
            int level = (int)Game.Level;
            if (_best[level] is not { } best || time < best)
            {
                _best[level] = time;
                Game.MarkBestTime();
            }
        }
        Save();
        return change.Value;
    }
}
