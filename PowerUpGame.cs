using System.Globalization;

namespace VACalculatorApp;

public enum SlideDirection { Up, Down, Left, Right }

/// <summary><see cref="Won"/> means the target has been reached and the player has not yet answered "keep going or new game".</summary>
/// <summary>One tile's part in a slide: the cell it was in and the cell it ended in. Two tiles that merged share an end cell.</summary>
public readonly record struct TileMove(int From, int To);

public enum PowerUpStatus { Playing, Won, Lost }

/// <summary>
/// The rules of Power Up: a 4x4 board where a move slides every tile toward one edge, equal tiles that meet
/// merge into one of double the value, and a new tile appears after every move that changed the board.
/// </summary>
public sealed class PowerUpGame
{
    public const int Size = 4;
    private const int CellCount = Size * Size;

    /// <summary>The goal value that means "no goal".</summary>
    public const int Endless = 0;

    public static IReadOnlyList<int> Goals { get; } = [1024, 2048, 4096, 8192, Endless];

    /// <summary>The largest tile a 4x4 board can hold.</summary>
    public const int LargestTile = 131072;

    /// <summary>The most any game can score: every tile from 4 to 131072 on the board, each built up from 2s.</summary>
    public const int LargestScore = 3_932_164;

    private const string SaveVersion = "1";

    private readonly Func<int, int> _nextRandom;
    private int[] _cells;

    // The board and score from before the last move, or null when there is nothing to take back.
    private int[]? _undoCells;
    private int _undoScore;

    /// <summary>Starts a new game with two tiles.</summary>
    /// <param name="nextRandom">Given n, returns a number from 0 to n - 1.</param>
    public PowerUpGame(int target, Func<int, int> nextRandom) : this(new int[CellCount], 0, target, nextRandom)
    {
        AddTile();
        AddTile();
    }

    private PowerUpGame(int[] cells, int score, int target, Func<int, int> nextRandom)
    {
        if (!Goals.Contains(target)) throw new ArgumentException("The target must be one of the goals.", nameof(target));
        if (score < 0 || score > LargestScore) throw new ArgumentException($"The score is from 0 to {LargestScore}.", nameof(score));

        _cells = cells;
        Score = score;
        Target = target;
        _nextRandom = nextRandom;
    }

    /// <summary>A game set up from 16 values, row by row, with 0 for an empty cell.</summary>
    public static PowerUpGame FromCells(IReadOnlyList<int> cells, int score, int target, Func<int, int> nextRandom)
    {
        if (cells.Count != CellCount) throw new ArgumentException($"A board has {CellCount} cells.", nameof(cells));
        if (!cells.All(IsEmptyOrTile)) throw new ArgumentException($"Every cell is empty (0) or a power of two from 2 to {LargestTile}.", nameof(cells));
        if (cells.All(value => value == 0)) throw new ArgumentException("A board needs at least one tile.", nameof(cells));
        if (cells.Count(value => value == LargestTile) > 1) throw new ArgumentException($"A board has room for only one {LargestTile}.", nameof(cells));

        return new PowerUpGame(cells.ToArray(), score, target, nextRandom);
    }

    /// <summary>
    /// The game as one line of text: version; target; score; the 16 cells; and, when a move can be taken back,
    /// the score and cells from before it. Example: <c>1;1024;4;4,0,...,2;0:2,2,0,...</c>
    /// </summary>
    public string Save()
    {
        string undo = _undoCells is null ? "" : $"{Number(_undoScore)}:{string.Join(',', _undoCells.Select(Number))}";
        return string.Join(';', SaveVersion, Number(Target), Number(Score), string.Join(',', _cells.Select(Number)), undo);
    }

    /// <summary>Rebuilds a saved game. Returns null for anything that is not a save this version wrote or could have written.</summary>
    public static PowerUpGame? TryRestore(string? saved, Func<int, int> nextRandom)
    {
        string[] parts = (saved ?? "").Split(';');
        if (parts.Length != 5 || parts[0] != SaveVersion) return null;
        if (!TryNumber(parts[1], out int target) || !TryNumber(parts[2], out int score)) return null;
        if (TryCells(parts[3]) is not { } cells) return null;

        PowerUpGame game;
        try
        {
            game = FromCells(cells, score, target, nextRandom);
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (parts[4].Length > 0)
        {
            string[] undo = parts[4].Split(':');
            if (undo.Length != 2 || !TryNumber(undo[0], out int undoScore) || undoScore < 0) return null;
            if (TryCells(undo[1]) is not { } undoCells || !undoCells.All(IsEmptyOrTile)) return null;
            if (!IsOneMoveLater(undoCells, undoScore, cells, score)) return null;

            game._undoCells = undoCells;
            game._undoScore = undoScore;
        }
        return game;
    }

    // True if "after" is what one slide of "before" leaves: the slid board, the points it earned, and one new 2 or 4.
    // A saved move to take back must pass this, so taking it back can only lead to a board the game really had.
    private static bool IsOneMoveLater(int[] before, int scoreBefore, int[] after, int scoreAfter)
    {
        foreach (SlideDirection direction in Enum.GetValues<SlideDirection>())
        {
            int[] slid = Slid(before, direction, out int gained);
            if (slid.SequenceEqual(before) || scoreBefore + gained != scoreAfter) continue;

            int[] changed = Enumerable.Range(0, CellCount).Where(index => slid[index] != after[index]).ToArray();
            if (changed.Length == 1 && slid[changed[0]] == 0 && after[changed[0]] is 2 or 4) return true;
        }
        return false;
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static bool TryNumber(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    private static int[]? TryCells(string text)
    {
        string[] parts = text.Split(',');
        if (parts.Length != CellCount) return null;

        var cells = new int[CellCount];
        for (int index = 0; index < CellCount; index++)
        {
            if (!TryNumber(parts[index], out cells[index])) return null;
        }
        return cells;
    }

    /// <summary>The 16 cells, row by row. 0 is an empty cell.</summary>
    public IReadOnlyList<int> Cells => _cells;

    public int Score { get; private set; }

    public int HighestTile => _cells.Max();

    /// <summary>The tile this game is played to, or <see cref="Endless"/>.</summary>
    public int Target { get; private set; }

    /// <summary>
    /// Worked out from the board: won while the highest tile meets the target, lost when the board is full with
    /// no equal neighbours. Keep going moves the target past the highest tile, so each win is reported once.
    /// </summary>
    public PowerUpStatus Status =>
        Target != Endless && HighestTile >= Target ? PowerUpStatus.Won
        : HasMove() ? PowerUpStatus.Playing
        : PowerUpStatus.Lost;

    /// <summary>One move can be taken back, but not while a win is waiting for an answer.</summary>
    public bool CanUndo => _undoCells is not null && Status != PowerUpStatus.Won;

    /// <summary>The first goal above a tile value, or <see cref="Endless"/> when the tile has passed them all.</summary>
    public static int NextGoalAbove(int tile) => Goals.FirstOrDefault(goal => goal > tile, Endless);

    /// <summary>Changes the target. If the highest tile already meets it, the game is won.</summary>
    public void SetTarget(int goal)
    {
        if (!Goals.Contains(goal)) throw new ArgumentException("The target must be one of the goals.", nameof(goal));
        Target = goal;
    }

    /// <summary>After a win: play on toward the next goal the board has not reached yet.</summary>
    public void KeepGoing()
    {
        if (Status == PowerUpStatus.Won) Target = NextGoalAbove(HighestTile);
    }

    /// <summary>Takes back the last move: the board, the score and the tile that appeared.</summary>
    public bool Undo()
    {
        if (!CanUndo) return false;

        _cells = _undoCells!;
        Score = _undoScore;
        _undoCells = null;
        LastSpawnIndex = -1;
        LastMoves = [];
        return true;
    }

    /// <summary>
    /// Where every tile went in the last slide, in board order of where it started; a tile that stayed put is listed too.
    /// Empty when no slide has happened since the game was set up or a move was taken back.
    /// </summary>
    public IReadOnlyList<TileMove> LastMoves { get; private set; } = [];

    /// <summary>The cell the newest tile appeared in, or -1 if no tile has appeared since the game was set up.</summary>
    public int LastSpawnIndex { get; private set; } = -1;

    /// <summary>
    /// Slides every tile toward one edge. Returns false, and changes nothing, if no tile can move or merge,
    /// or if the game is won (waiting for an answer) or lost.
    /// </summary>
    public bool Slide(SlideDirection direction)
    {
        if (Status != PowerUpStatus.Playing) return false;

        var moves = new List<TileMove>();
        int[] cells = Slid(_cells, direction, out int gained, moves);
        if (cells.SequenceEqual(_cells)) return false;

        LastMoves = moves.OrderBy(move => move.From).ToArray();

        _undoCells = _cells;
        _undoScore = Score;
        _cells = cells;
        Score += gained;
        AddTile();
        return true;
    }

    // The board after every tile has slid toward one edge, before any new tile appears, and the points that earned.
    // When "moves" is given, it receives where each tile went.
    private static int[] Slid(int[] board, SlideDirection direction, out int gained, List<TileMove>? moves = null)
    {
        int[] cells = (int[])board.Clone();
        var endsAt = new int[Size];
        gained = 0;

        for (int line = 0; line < Size; line++)
        {
            int[] indexes = LineIndexes(direction, line);
            int[] slid = SlideLine(indexes.Select(index => board[index]).ToArray(), endsAt, ref gained);
            for (int i = 0; i < Size; i++)
            {
                cells[indexes[i]] = slid[i];
                if (board[indexes[i]] != 0) moves?.Add(new TileMove(indexes[i], indexes[endsAt[i]]));
            }
        }
        return cells;
    }

    // The cells of one row or column, starting at the edge the tiles move toward.
    private static int[] LineIndexes(SlideDirection direction, int line)
    {
        var indexes = new int[Size];
        for (int step = 0; step < Size; step++)
        {
            indexes[step] = direction switch
            {
                SlideDirection.Left => line * Size + step,
                SlideDirection.Right => line * Size + (Size - 1 - step),
                SlideDirection.Up => step * Size + line,
                _ => (Size - 1 - step) * Size + line,
            };
        }
        return indexes;
    }

    // Tiles close up toward the start of the line. Two equal neighbours merge once: 2 2 2 2 gives 4 4, not 8.
    // endsAt[i] receives the place in the line where the tile at place i ends up.
    private static int[] SlideLine(int[] line, int[] endsAt, ref int gained)
    {
        var result = new int[Size];
        int next = 0;
        bool lastWasMerged = false;

        for (int place = 0; place < Size; place++)
        {
            int value = line[place];
            if (value == 0) continue;

            if (next > 0 && result[next - 1] == value && !lastWasMerged)
            {
                result[next - 1] = value * 2;
                gained += value * 2;
                lastWasMerged = true;
                endsAt[place] = next - 1;
            }
            else
            {
                endsAt[place] = next;
                result[next++] = value;
                lastWasMerged = false;
            }
        }
        return result;
    }

    // A 2 nine times in ten, otherwise a 4, in a random empty cell.
    private void AddTile()
    {
        int[] empty = Enumerable.Range(0, CellCount).Where(index => _cells[index] == 0).ToArray();
        if (empty.Length == 0) return;

        int index = empty[_nextRandom(empty.Length)];
        _cells[index] = _nextRandom(10) == 0 ? 4 : 2;
        LastSpawnIndex = index;
    }

    private bool HasMove()
    {
        for (int index = 0; index < CellCount; index++)
        {
            if (_cells[index] == 0) return true;
            bool hasRightNeighbour = index % Size < Size - 1;
            if (hasRightNeighbour && _cells[index] == _cells[index + 1]) return true;
            if (index + Size < CellCount && _cells[index] == _cells[index + Size]) return true;
        }
        return false;
    }

    internal static bool IsEmptyOrTile(int value) => value == 0 || (value >= 2 && value <= LargestTile && (value & (value - 1)) == 0);
}
