using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuStyleTests
{
    private static double Contrast(string a, string b) => PowerUpTileStyle.ContrastRatio(a, b);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Every_number_is_readable_on_a_plain_and_on_a_selected_cell(bool dark)
    {
        var colors = SudokuStyle.Colors(dark);

        foreach (string text in new[] { colors.Given, colors.Entry, colors.Note })
        {
            Assert.True(Contrast(text, colors.Cell) >= 4.5, $"{text} on {colors.Cell}");
            Assert.True(Contrast(text, colors.SelectedCell) >= 4.5, $"{text} on {colors.SelectedCell}");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_selected_cell_stands_out_and_givens_differ_from_the_players_numbers(bool dark)
    {
        var colors = SudokuStyle.Colors(dark);

        Assert.True(Contrast(colors.SelectedCell, colors.Cell) >= 1.25);
        Assert.NotEqual(colors.Given, colors.Entry);
        Assert.True(Contrast(colors.Given, colors.Entry) >= 1.5, "givens and entries must not rely on weight alone");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_lines_show_against_the_cells_and_the_box_lines_are_the_stronger(bool dark)
    {
        var colors = SudokuStyle.Colors(dark);

        Assert.True(Contrast(colors.ThinLine, colors.Cell) >= 1.5);
        Assert.True(Contrast(colors.ThickLine, colors.Cell) >= 3);
        Assert.True(Contrast(colors.ThickLine, colors.Cell) > Contrast(colors.ThinLine, colors.Cell));
    }

    [Fact]
    public void The_two_themes_are_different()
    {
        Assert.NotEqual(SudokuStyle.Colors(false), SudokuStyle.Colors(true));
    }

    [Theory]
    [InlineData(28)]
    [InlineData(36)]
    [InlineData(56)]
    public void A_number_and_a_full_set_of_notes_fit_their_cell(double cell)
    {
        double digit = SudokuStyle.DigitSize(cell), note = SudokuStyle.NoteSize(cell);

        Assert.True(1.4 * digit <= cell, "a number's line is about 1.4 times its size");
        Assert.True(0.62 * digit <= 0.8 * cell);
        Assert.True(digit >= 0.45 * cell, "numbers should fill a good part of the cell");

        Assert.True(3 * 1.4 * note <= cell, "three lines of notes");
        Assert.True((3 * 0.62 + 2 * 0.3) * note <= 0.9 * cell, "three notes and two spaces across");
        Assert.True(note >= 0.2 * cell, "notes should not be smaller than they need to be");
    }
}
