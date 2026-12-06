using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuTextTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(7, "0:07")]
    [InlineData(59.9, "0:59")]
    [InlineData(60, "1:00")]
    [InlineData(754, "12:34")]
    [InlineData(3599, "59:59")]
    [InlineData(3600, "1:00:00")]
    [InlineData(3723, "1:02:03")]
    [InlineData(359999, "99:59:59")]
    public void Time_is_written_as_minutes_and_seconds_with_hours_when_there_are_any(double seconds, string expected)
    {
        Assert.Equal(expected, SudokuText.Time(TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(SudokuLevel.Easy, "Easy")]
    [InlineData(SudokuLevel.Medium, "Medium")]
    [InlineData(SudokuLevel.Hard, "Hard")]
    public void Levels_have_names(SudokuLevel level, string name)
    {
        Assert.Equal(name, SudokuText.LevelName(level));
    }

    [Fact]
    public void Notes_sit_in_three_rows_of_three_with_a_gap_where_a_number_is_missing()
    {
        const char gap = '\u00A0'; // a space that is kept at the end of a line

        Assert.Equal("1 2 3\n4 5 6\n7 8 9", SudokuText.NotesGrid(0b1_1111_1111));
        Assert.Equal($"1 {gap} {gap}\n{gap} 5 {gap}\n{gap} {gap} 9", SudokuText.NotesGrid(0b1_0001_0001));
        Assert.Equal("", SudokuText.NotesGrid(0));
    }

    [Fact]
    public void A_cell_is_described_by_its_place_and_what_it_holds()
    {
        SudokuGame game = SudokuGameTests.Game();
        game.Place(2 * 9 + 4, 7);           // row 3, column 5
        game.ToggleNote(2 * 9 + 6, 2);      // row 3, column 7
        game.ToggleNote(2 * 9 + 6, 1);

        Assert.Equal("Row 1, column 1, 5, given", SudokuText.Cell(game, 0));
        Assert.Equal("Row 3, column 2, 9, given", SudokuText.Cell(game, 2 * 9 + 1));
        Assert.Equal("Row 3, column 5, 7", SudokuText.Cell(game, 2 * 9 + 4));
        Assert.Equal("Row 3, column 6, empty", SudokuText.Cell(game, 2 * 9 + 5));
        Assert.Equal("Row 3, column 7, notes 1, 2", SudokuText.Cell(game, 2 * 9 + 6));
        Assert.Equal("Row 9, column 9, 9, given", SudokuText.Cell(game, 80));
    }
}
