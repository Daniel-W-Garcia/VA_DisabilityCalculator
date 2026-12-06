namespace VACalculatorApp;

/// <summary>The words and figures the Sudoku screen shows and says.</summary>
public static class SudokuText
{
    // A space that is not trimmed from the end of a line. In the fixed-width font notes are drawn in, it is as wide as a digit.
    private const char Gap = '\u00A0';

    /// <summary>"0:07", "12:34", "1:02:03".</summary>
    public static string Time(TimeSpan time)
    {
        long seconds = (long)time.TotalSeconds;
        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60}:{seconds % 60:00}";
    }

    public static string LevelName(SudokuLevel level) => level switch
    {
        SudokuLevel.Easy => "Easy",
        SudokuLevel.Medium => "Medium",
        _ => "Hard",
    };

    /// <summary>A cell's notes as three rows of three: 1 top left, 9 bottom right, a gap for each number not noted.</summary>
    public static string NotesGrid(int mask)
    {
        if (mask == 0) return "";

        var rows = new string[3];
        for (int row = 0; row < 3; row++)
        {
            rows[row] = string.Join(' ', Enumerable.Range(row * 3, 3).Select(bit => (mask & (1 << bit)) != 0 ? (char)('1' + bit) : Gap));
        }
        return string.Join('\n', rows);
    }

    /// <summary>What a screen reader says for a cell: "Row 3, column 4, 5, given", "... 7", "... empty", "... notes 1, 2".</summary>
    public static string Cell(SudokuGame game, int cell)
    {
        string place = $"Row {cell / SudokuSolver.Side + 1}, column {cell % SudokuSolver.Side + 1}";
        int value = game.Cells[cell], notes = game.Notes(cell);

        if (value != 0) return game.IsGiven(cell) ? $"{place}, {value}, given" : $"{place}, {value}";
        if (notes == 0) return $"{place}, empty";

        return $"{place}, notes {string.Join(", ", Enumerable.Range(1, SudokuSolver.Side).Where(digit => (notes & (1 << (digit - 1))) != 0))}";
    }
}
