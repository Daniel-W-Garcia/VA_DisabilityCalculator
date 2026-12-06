namespace VACalculatorApp;

public enum SlideDirection { Up, Down, Left, Right }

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

    private readonly Func<int, int> _nextRandom;
    private int[] _cells;

    /// <summary>Starts a new game with two tiles.</summary>
    /// <param name="nextRandom">Given n, returns a number from 0 to n - 1.</param>
    public PowerUpGame(int target, Func<int, int> nextRandom) : this(new int[CellCount], 0, target, nextRandom)
    {
        AddTile();
        AddTile();
    }

    private PowerUpGame(int[] cells, int score, int target, Func<int, int> nextRandom)
    {
        _cells = cells;
        Score = score;
        _nextRandom = nextRandom;
    }

    /// <summary>A game set up from 16 values, row by row, with 0 for an empty cell.</summary>
    public static PowerUpGame FromCells(IReadOnlyList<int> cells, int score, int target, Func<int, int> nextRandom)
    {
        if (cells.Count != CellCount) throw new ArgumentException($"A board has {CellCount} cells.", nameof(cells));
        if (!cells.All(IsEmptyOrTile)) throw new ArgumentException("Every cell is empty (0) or a power of two from 2 up.", nameof(cells));

        return new PowerUpGame(cells.ToArray(), score, target, nextRandom);
    }

    /// <summary>The 16 cells, row by row. 0 is an empty cell.</summary>
    public IReadOnlyList<int> Cells => _cells;

    public int Score { get; private set; }

    public int HighestTile => _cells.Max();

    /// <summary>The cell the newest tile appeared in, or -1 if no tile has appeared since the game was set up.</summary>
    public int LastSpawnIndex { get; private set; } = -1;

    /// <summary>Slides every tile toward one edge. Returns false, and changes nothing, if no tile can move or merge.</summary>
    public bool Slide(SlideDirection direction)
    {
        int[] cells = (int[])_cells.Clone();
        int gained = 0;

        for (int line = 0; line < Size; line++)
        {
            int[] indexes = LineIndexes(direction, line);
            int[] slid = SlideLine(indexes.Select(index => cells[index]).ToArray(), ref gained);
            for (int i = 0; i < Size; i++) cells[indexes[i]] = slid[i];
        }

        if (cells.SequenceEqual(_cells)) return false;

        _cells = cells;
        Score += gained;
        AddTile();
        return true;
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
    private static int[] SlideLine(int[] line, ref int gained)
    {
        var result = new int[Size];
        int next = 0;
        bool lastWasMerged = false;

        foreach (int value in line)
        {
            if (value == 0) continue;

            if (next > 0 && result[next - 1] == value && !lastWasMerged)
            {
                result[next - 1] = value * 2;
                gained += value * 2;
                lastWasMerged = true;
            }
            else
            {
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

    private static bool IsEmptyOrTile(int value) => value == 0 || (value >= 2 && (value & (value - 1)) == 0);
}
