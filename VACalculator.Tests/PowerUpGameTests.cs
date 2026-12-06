using VACalculatorApp;

namespace VACalculator.Tests;

public class PowerUpGameTests
{
    /// <summary>Random numbers handed out in order. Asking for more than were scripted fails the test.</summary>
    internal static Func<int, int> Scripted(params int[] values)
    {
        var queue = new Queue<int>(values);
        return _ => queue.Count > 0 ? queue.Dequeue() : throw new InvalidOperationException("No random number was expected here");
    }

    /// <summary>Always the last empty cell, always a 2.</summary>
    internal static readonly Func<int, int> LastCellAndATwo = n => n - 1;

    internal static PowerUpGame Game(int[] cells, int score = 0, int target = PowerUpGame.Endless, Func<int, int>? random = null) =>
        PowerUpGame.FromCells(cells, score, target, random ?? LastCellAndATwo);

    private static int[] WithFirstRow(params int[] row) => [.. row, .. new int[12]];

    private static int[] WithFirstColumn(params int[] column)
    {
        var cells = new int[16];
        for (int row = 0; row < 4; row++) cells[row * 4] = column[row];
        return cells;
    }

    private static int[] FirstRow(PowerUpGame game) => game.Cells.Take(4).ToArray();

    private static int[] FirstColumn(PowerUpGame game) => [game.Cells[0], game.Cells[4], game.Cells[8], game.Cells[12]];

    [Fact]
    public void A_new_game_has_two_tiles_and_no_score()
    {
        // First tile: empty cell 0, roll 5 (a 2). Second: empty cell 0 of the 15 left (the board's second cell), roll 0 (a 4).
        var game = new PowerUpGame(1024, Scripted(0, 5, 0, 0));

        Assert.Equal([2, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], game.Cells);
        Assert.Equal(0, game.Score);
        Assert.Equal(4, game.HighestTile);
    }

    [Theory]
    [InlineData(SlideDirection.Left, new[] { 2, 4, 0, 0 })]
    [InlineData(SlideDirection.Right, new[] { 0, 0, 2, 4 })]
    public void Tiles_slide_to_the_edge_of_their_row(SlideDirection direction, int[] expected)
    {
        var game = Game(WithFirstRow(0, 2, 0, 4));

        Assert.True(game.Slide(direction));

        Assert.Equal(expected, FirstRow(game));
    }

    [Theory]
    [InlineData(SlideDirection.Up, new[] { 2, 4, 0, 0 })]
    [InlineData(SlideDirection.Down, new[] { 0, 0, 2, 4 })]
    public void Tiles_slide_to_the_edge_of_their_column(SlideDirection direction, int[] expected)
    {
        var game = Game(WithFirstColumn(0, 2, 0, 4));

        Assert.True(game.Slide(direction));

        Assert.Equal(expected, FirstColumn(game));
    }

    [Theory]
    [InlineData(new[] { 2, 2, 2, 2 }, SlideDirection.Left, new[] { 4, 4, 0, 0 })]
    [InlineData(new[] { 2, 2, 2, 0 }, SlideDirection.Left, new[] { 4, 2, 0, 0 })]
    [InlineData(new[] { 4, 4, 8, 0 }, SlideDirection.Left, new[] { 8, 8, 0, 0 })]
    [InlineData(new[] { 2, 0, 2, 4 }, SlideDirection.Left, new[] { 4, 4, 0, 0 })]
    [InlineData(new[] { 2, 2, 2, 0 }, SlideDirection.Right, new[] { 0, 0, 2, 4 })]
    [InlineData(new[] { 2, 2, 2, 2 }, SlideDirection.Right, new[] { 0, 0, 4, 4 })]
    public void A_tile_merges_once_per_move(int[] row, SlideDirection direction, int[] expected)
    {
        var game = Game(WithFirstRow(row));

        game.Slide(direction);

        Assert.Equal(expected, FirstRow(game));
    }

    [Fact]
    public void Each_merge_adds_the_new_tiles_value_to_the_score()
    {
        var game = Game(WithFirstRow(2, 2, 4, 4), score: 100);

        game.Slide(SlideDirection.Left);

        Assert.Equal(112, game.Score); // a 4 and an 8
        Assert.Equal(8, game.HighestTile);
    }

    [Theory]
    [InlineData(3, 2)] // nine rolls in ten give a 2
    [InlineData(9, 2)]
    [InlineData(0, 4)] // one in ten gives a 4
    public void A_new_tile_appears_after_a_move_in_the_chosen_empty_cell(int valueRoll, int expectedValue)
    {
        // After sliding left the first row is 2 4 . . ; empty cell number 3 (counting row by row from 0) is the second row's second cell.
        var game = Game(WithFirstRow(0, 2, 0, 4), random: Scripted(3, valueRoll));

        game.Slide(SlideDirection.Left);

        Assert.Equal(expectedValue, game.Cells[5]);
        Assert.Equal(5, game.LastSpawnIndex);
        Assert.Equal(3, game.Cells.Count(value => value != 0));
    }

    [Fact]
    public void A_move_that_changes_nothing_is_not_a_move()
    {
        var game = Game(WithFirstRow(2, 4, 0, 0), score: 8, random: Scripted());

        Assert.False(game.Slide(SlideDirection.Left));

        Assert.Equal(WithFirstRow(2, 4, 0, 0), game.Cells);
        Assert.Equal(8, game.Score);
        Assert.Equal(-1, game.LastSpawnIndex);
    }

    [Fact]
    public void A_whole_board_moves_together()
    {
        var game = Game(
        [
            2, 0, 0, 2,
            0, 4, 4, 0,
            8, 0, 0, 0,
            2, 4, 8, 16,
        ], random: Scripted(0, 5)); // new 2 in the first empty cell

        game.Slide(SlideDirection.Right);

        Assert.Equal(
        [
            2, 0, 0, 4,
            0, 0, 0, 8,
            0, 0, 0, 8,
            2, 4, 8, 16,
        ], game.Cells);
        Assert.Equal(12, game.Score);
    }

    [Theory]
    [InlineData(15, 2)]
    [InlineData(17, 2)]
    [InlineData(16, 3)]
    [InlineData(16, 1)]
    [InlineData(16, -2)]
    public void A_board_that_is_not_16_powers_of_two_is_refused(int count, int value)
    {
        int[] cells = Enumerable.Repeat(value, count).ToArray();

        Assert.Throws<ArgumentException>(() => Game(cells));
    }
}
