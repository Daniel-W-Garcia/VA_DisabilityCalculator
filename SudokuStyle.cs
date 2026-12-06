namespace VACalculatorApp;

/// <summary>The Sudoku grid's colours and number sizes, from the app's purple palette.</summary>
public static class SudokuStyle
{
    /// <summary>
    /// Colours as "#RRGGBB". Givens and the player's numbers differ in colour as well as weight. Only the selected
    /// cell is ever coloured differently from the rest.
    /// </summary>
    public static (string Cell, string SelectedCell, string Given, string Entry, string Note, string ThinLine, string ThickLine)
        Colors(bool darkTheme) =>
        darkTheme
            ? ("#1F1F23", "#463C70", "#FFFFFF", "#C3B5F0", "#C8C8D4", "#55536A", "#AC99EA")
            : ("#FFFFFF", "#CBBFF2", "#141414", "#512BD4", "#4A4760", "#ACACBA", "#2B0B98");

    /// <summary>The size of a number in a cell of this size. Not scaled by the system font, so it always fits.</summary>
    public static double DigitSize(double cellSize) => cellSize * 0.56;

    /// <summary>The size of a note, three rows of three to a cell.</summary>
    public static double NoteSize(double cellSize) => cellSize * 0.23;
}
