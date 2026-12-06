using System.Globalization;

namespace VACalculatorApp;

/// <summary>What a change did to the game.</summary>
public enum SudokuChange
{
    /// <summary>The change was not allowed, or made no difference.</summary>
    Nothing,

    Changed,

    /// <summary>The grid is full and right. The game is over.</summary>
    Solved,

    /// <summary>The change filled the last empty cell and the grid is not right.</summary>
    FullButWrong,
}

/// <summary>
/// One puzzle being played: the givens, the player's numbers and notes, the undo history and the time spent.
/// The game never says whether a number is right. It only reports, once the grid is full, whether it is solved.
/// </summary>
public sealed class SudokuGame
{
    public const string SaveVersion = "1";

    /// <summary>Undo goes back this many changes.</summary>
    public const int MostUndoSteps = 2000;

    /// <summary>The time stops counting here.</summary>
    public static readonly TimeSpan LongestTime = new(99, 59, 59);

    private const int CellCount = SudokuSolver.CellCount;
    private const int AllNotes = 0b1_1111_1111;

    // What a cell held before a change.
    private readonly record struct Step(int Cell, int Value, int Notes);

    private readonly int[] _givens;
    private readonly int[] _cells;
    private readonly int[] _notes;
    private readonly List<Step> _undo = [];

    private SudokuGame(int[] givens, int[] cells, int[] notes, SudokuLevel level)
    {
        _givens = givens;
        _cells = cells;
        _notes = notes;
        Level = level;
        IsSolved = IsFull && !SudokuSolver.BreaksARule(_cells);
    }

    /// <exception cref="ArgumentException">The givens leave no cell empty or do not have exactly one solution.</exception>
    public static SudokuGame Start(IReadOnlyList<int> givens, SudokuLevel level)
    {
        if (!IsAPuzzle(givens))
        {
            throw new ArgumentException("The givens must leave a cell empty and have exactly one solution.", nameof(givens));
        }
        if (!Enum.IsDefined(level)) throw new ArgumentOutOfRangeException(nameof(level));

        return new SudokuGame(givens.ToArray(), givens.ToArray(), new int[CellCount], level);
    }

    private static bool IsAPuzzle(IReadOnlyList<int> givens) =>
        givens.Count == CellCount && givens.Contains(0) && SudokuSolver.CountSolutions(givens) == 1;

    public SudokuLevel Level { get; }

    /// <summary>The givens and the player's numbers, row by row. 0 is an empty cell.</summary>
    public IReadOnlyList<int> Cells => _cells;

    public bool IsGiven(int cell) => _givens[cell] != 0;

    /// <summary>The player's notes in a cell: bit <c>d - 1</c> is set when <c>d</c> is noted.</summary>
    public int Notes(int cell) => _notes[cell];

    public bool IsFull => Array.IndexOf(_cells, 0) < 0;

    public bool IsSolved { get; private set; }

    public bool CanUndo => !IsSolved && _undo.Count > 0;

    /// <summary>True if the player has a number or a note anywhere.</summary>
    public bool HasPlayerMarks
    {
        get
        {
            for (int cell = 0; cell < CellCount; cell++)
            {
                if (_notes[cell] != 0 || _cells[cell] != _givens[cell]) return true;
            }
            return false;
        }
    }

    /// <summary>The cell the last change or undo touched, or -1.</summary>
    public int LastChangedCell { get; private set; } = -1;

    public TimeSpan Elapsed { get; private set; }

    /// <summary>Set by the session when this puzzle's time was the best for its level.</summary>
    public bool BestTime { get; private set; }

    /// <summary>Set once the player has answered the "solved" message.</summary>
    public bool SolvedAnswered { get; private set; }

    public void MarkBestTime() => BestTime = IsSolved;

    public void MarkSolvedAnswered() => SolvedAnswered = IsSolved;

    /// <summary>Counts time spent on the puzzle. Nothing is added once it is solved.</summary>
    public void AddTime(TimeSpan time)
    {
        if (IsSolved || time <= TimeSpan.Zero) return;

        Elapsed = time >= LongestTime - Elapsed ? LongestTime : Elapsed + time;
    }

    /// <summary>Puts a number in a cell, replacing the player's number and clearing that cell's notes.</summary>
    public SudokuChange Place(int cell, int digit)
    {
        if (!CanChange(cell) || !IsDigit(digit) || _cells[cell] == digit) return SudokuChange.Nothing;

        return Apply(cell, digit, 0);
    }

    /// <summary>Empties a cell: its number, or its notes if it has no number.</summary>
    public SudokuChange Erase(int cell)
    {
        if (!CanChange(cell) || (_cells[cell] == 0 && _notes[cell] == 0)) return SudokuChange.Nothing;

        return Apply(cell, 0, 0);
    }

    /// <summary>Adds a note to an empty cell, or removes it if it is there.</summary>
    public SudokuChange ToggleNote(int cell, int digit)
    {
        if (!CanChange(cell) || !IsDigit(digit) || _cells[cell] != 0) return SudokuChange.Nothing;

        return Apply(cell, 0, _notes[cell] ^ (1 << (digit - 1)));
    }

    /// <summary>Takes back the last change.</summary>
    public SudokuChange Undo()
    {
        if (!CanUndo) return SudokuChange.Nothing;

        bool wasFull = IsFull;
        Step step = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _cells[step.Cell] = step.Value;
        _notes[step.Cell] = step.Notes;
        LastChangedCell = step.Cell;
        return After(wasFull);
    }

    private bool CanChange(int cell) => !IsSolved && cell >= 0 && cell < CellCount && _givens[cell] == 0;

    private static bool IsDigit(int digit) => digit >= 1 && digit <= SudokuSolver.Side;

    private SudokuChange Apply(int cell, int value, int notes)
    {
        bool wasFull = IsFull;
        if (_undo.Count == MostUndoSteps) _undo.RemoveAt(0);
        _undo.Add(new Step(cell, _cells[cell], _notes[cell]));
        _cells[cell] = value;
        _notes[cell] = notes;
        LastChangedCell = cell;
        return After(wasFull);
    }

    // The whole grid is checked only when it is full, and the player is told only "solved" or "not solved".
    private SudokuChange After(bool wasFull)
    {
        if (!IsFull) return SudokuChange.Changed;

        if (!SudokuSolver.BreaksARule(_cells))
        {
            IsSolved = true;
            return SudokuChange.Solved;
        }
        return wasFull ? SudokuChange.Changed : SudokuChange.FullButWrong;
    }

    /// <summary>
    /// The game as one line: version; level; whole seconds; best-time and answered flags; the 81 givens; the 81
    /// cells; the 81 note masks; the undo steps as cell:number:notes, oldest first.
    /// </summary>
    public string Save() =>
        string.Join(';',
            SaveVersion,
            ((int)Level).ToString(CultureInfo.InvariantCulture),
            ((long)Elapsed.TotalSeconds).ToString(CultureInfo.InvariantCulture),
            (BestTime ? "1" : "0") + (SolvedAnswered ? "1" : "0"),
            string.Concat(_givens),
            string.Concat(_cells),
            string.Join(',', _notes),
            string.Join(',', _undo.Select(step => $"{step.Cell}:{step.Value}:{step.Notes}")));

    /// <summary>The saved game, or null if the text is not a game that could have been saved by <see cref="Save"/>.</summary>
    public static SudokuGame? TryRestore(string? saved)
    {
        if (saved is null) return null;

        string[] parts = saved.Split(';');
        if (parts.Length != 8 || parts[0] != SaveVersion) return null;

        if (parts[1].Length != 1 || parts[1][0] < '0' || parts[1][0] > '2') return null;
        var level = (SudokuLevel)(parts[1][0] - '0');

        if (!TryNumber(parts[2], (int)LongestTime.TotalSeconds, out int seconds)) return null;

        string flags = parts[3];
        if (flags.Length != 2 || flags.Any(flag => flag != '0' && flag != '1')) return null;

        int[]? givens = Digits(parts[4]), cells = Digits(parts[5]);
        if (givens is null || cells is null || !IsAPuzzle(givens)) return null;

        string[] noteParts = parts[6].Split(',');
        if (noteParts.Length != CellCount) return null;

        var notes = new int[CellCount];
        for (int cell = 0; cell < CellCount; cell++)
        {
            // A given shows in the cells as itself, and a cell holds a number or notes, never both.
            if (givens[cell] != 0 && cells[cell] != givens[cell]) return null;
            if (!TryNumber(noteParts[cell], AllNotes, out notes[cell])) return null;
            if (notes[cell] != 0 && cells[cell] != 0) return null;
        }

        var game = new SudokuGame(givens, cells, notes, level) { Elapsed = TimeSpan.FromSeconds(seconds) };

        if (parts[7].Length > 0)
        {
            string[] steps = parts[7].Split(',');
            if (steps.Length > MostUndoSteps) return null;

            foreach (string step in steps)
            {
                string[] fields = step.Split(':');
                if (fields.Length != 3
                    || !TryNumber(fields[0], CellCount - 1, out int cell) || givens[cell] != 0
                    || !TryNumber(fields[1], SudokuSolver.Side, out int value)
                    || !TryNumber(fields[2], AllNotes, out int stepNotes)
                    || (value != 0 && stepNotes != 0))
                {
                    return null;
                }
                game._undo.Add(new Step(cell, value, stepNotes));
            }
        }

        bool best = flags[0] == '1', answered = flags[1] == '1';
        if ((best || answered) && !game.IsSolved) return null;
        game.BestTime = best;
        game.SolvedAnswered = answered;
        return game;
    }

    private static int[]? Digits(string text)
    {
        if (text.Length != CellCount) return null;

        var digits = new int[CellCount];
        for (int cell = 0; cell < CellCount; cell++)
        {
            if (text[cell] < '0' || text[cell] > '9') return null;
            digits[cell] = text[cell] - '0';
        }
        return digits;
    }

    // A whole number from 0 to most, written with digits only.
    private static bool TryNumber(string text, int most, out int value)
    {
        value = 0;
        return text.Length is > 0 and <= 6
               && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)
               && value <= most;
    }
}
