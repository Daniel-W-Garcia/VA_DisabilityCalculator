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

    // ---- Goal, win, loss ----

    private static readonly int[] FullWithNoEqualNeighbours =
    [
        2, 4, 2, 4,
        4, 2, 4, 2,
        2, 4, 2, 4,
        4, 2, 4, 2,
    ];

    [Fact]
    public void A_new_game_is_being_played()
    {
        var game = new PowerUpGame(1024, LastCellAndATwo);

        Assert.Equal(PowerUpStatus.Playing, game.Status);
        Assert.Equal(1024, game.Target);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Reaching_the_target_wins()
    {
        var game = Game(WithFirstRow(512, 512, 0, 0), target: 1024);
        Assert.Equal(PowerUpStatus.Playing, game.Status);

        game.Slide(SlideDirection.Left);

        Assert.Equal(PowerUpStatus.Won, game.Status);
    }

    [Fact]
    public void No_move_is_accepted_while_a_win_is_waiting()
    {
        var game = Game(WithFirstRow(512, 512, 0, 0), target: 1024);
        game.Slide(SlideDirection.Left);
        int[] won = game.Cells.ToArray();

        Assert.False(game.Slide(SlideDirection.Down));

        Assert.Equal(won, game.Cells);
    }

    [Theory]
    [InlineData(1024, 1024, 2048)]
    [InlineData(4096, 1024, 8192)] // steps already met are passed over
    [InlineData(2048, 2048, 4096)]
    [InlineData(8192, 8192, PowerUpGame.Endless)]
    [InlineData(16384, 4096, PowerUpGame.Endless)]
    public void Keep_going_raises_the_target_to_the_next_step_not_yet_reached(int highestTile, int target, int expectedTarget)
    {
        var game = Game(WithFirstRow(highestTile, 2, 0, 0), target: target);
        Assert.Equal(PowerUpStatus.Won, game.Status);

        game.KeepGoing();

        Assert.Equal(expectedTarget, game.Target);
        Assert.Equal(PowerUpStatus.Playing, game.Status);
    }

    [Fact]
    public void Keep_going_does_nothing_when_no_win_is_waiting()
    {
        var game = Game(WithFirstRow(2, 4, 0, 0), target: 1024);

        game.KeepGoing();

        Assert.Equal(1024, game.Target);
    }

    [Fact]
    public void Endless_never_wins()
    {
        var game = Game(WithFirstRow(8192, 8192, 0, 0), target: PowerUpGame.Endless);

        game.Slide(SlideDirection.Left);

        Assert.Equal(16384, game.HighestTile);
        Assert.Equal(PowerUpStatus.Playing, game.Status);
    }

    [Fact]
    public void Choosing_a_goal_already_met_wins_once()
    {
        var game = Game(WithFirstRow(2048, 2, 0, 0), target: PowerUpGame.Endless);

        game.SetTarget(1024);
        Assert.Equal(PowerUpStatus.Won, game.Status);

        game.KeepGoing();
        Assert.Equal(PowerUpStatus.Playing, game.Status);
        Assert.Equal(4096, game.Target);
    }

    [Fact]
    public void Choosing_a_goal_not_yet_met_just_changes_the_target()
    {
        var game = Game(WithFirstRow(512, 2, 0, 0), target: 1024);

        game.SetTarget(4096);

        Assert.Equal(4096, game.Target);
        Assert.Equal(PowerUpStatus.Playing, game.Status);
    }

    [Fact]
    public void A_goal_that_is_not_on_the_list_is_refused()
    {
        var game = Game(WithFirstRow(2, 4, 0, 0));

        Assert.Throws<ArgumentException>(() => game.SetTarget(512));
        Assert.Throws<ArgumentException>(() => Game(WithFirstRow(2, 4, 0, 0), target: 3));
        Assert.Throws<ArgumentException>(() => new PowerUpGame(-1, LastCellAndATwo));
    }

    [Fact]
    public void A_full_board_with_no_equal_neighbours_is_lost()
    {
        var game = Game(FullWithNoEqualNeighbours, target: 1024);

        Assert.Equal(PowerUpStatus.Lost, game.Status);
        Assert.False(game.Slide(SlideDirection.Left));
    }

    [Theory]
    [InlineData(15, 4)]  // the last cell now equals the cells to its left and above it
    [InlineData(0, 4)]   // the first cell now equals the cells to its right and below it
    [InlineData(0, 0)]   // an empty cell
    public void A_board_with_a_possible_move_is_not_lost(int index, int value)
    {
        int[] cells = FullWithNoEqualNeighbours.ToArray();
        cells[index] = value;

        Assert.Equal(PowerUpStatus.Playing, Game(cells, target: 1024).Status);
    }

    [Fact]
    public void The_move_that_fills_the_board_loses_the_game()
    {
        int[] cells = FullWithNoEqualNeighbours.ToArray();
        (cells[0], cells[1], cells[2], cells[3]) = (0, 2, 4, 2);
        var game = Game(cells, target: 1024, random: Scripted(0, 0)); // the only empty cell gets a 4

        Assert.True(game.Slide(SlideDirection.Left));

        Assert.Equal(FullWithNoEqualNeighbours, game.Cells);
        Assert.Equal(PowerUpStatus.Lost, game.Status);
    }

    [Fact]
    public void A_winning_move_that_also_fills_the_board_is_a_win_first_and_a_loss_after_keep_going()
    {
        var game = Game(
        [
            512, 512, 4, 2,
            2, 8, 4, 8,
            4, 2, 8, 2,
            2, 4, 2, 4,
        ], target: 1024, random: Scripted(0, 0)); // the freed cell gets a 4

        game.Slide(SlideDirection.Left);
        Assert.Equal([1024, 4, 2, 4], game.Cells.Take(4));
        Assert.Equal(PowerUpStatus.Won, game.Status);

        game.KeepGoing();
        Assert.Equal(PowerUpStatus.Lost, game.Status);
        Assert.Equal(2048, game.Target);
    }

    [Theory]
    [InlineData(2, 1024)]
    [InlineData(512, 1024)]
    [InlineData(1024, 2048)]
    [InlineData(2048, 4096)]
    [InlineData(4096, 8192)]
    [InlineData(8192, PowerUpGame.Endless)]
    [InlineData(131072, PowerUpGame.Endless)]
    public void The_next_goal_is_the_first_one_above_the_tile(int tile, int expected)
    {
        Assert.Equal(expected, PowerUpGame.NextGoalAbove(tile));
    }

    // ---- Undo ----

    [Fact]
    public void Undo_restores_the_board_and_score_from_before_the_move()
    {
        var game = Game(WithFirstRow(2, 2, 0, 0), score: 10);
        game.Slide(SlideDirection.Left);
        Assert.Equal(14, game.Score);
        Assert.True(game.CanUndo);

        Assert.True(game.Undo());

        Assert.Equal(WithFirstRow(2, 2, 0, 0), game.Cells);
        Assert.Equal(10, game.Score);
        Assert.Equal(-1, game.LastSpawnIndex);
    }

    [Fact]
    public void Undo_is_one_step_only()
    {
        var game = Game(WithFirstRow(2, 2, 0, 0));
        game.Slide(SlideDirection.Left);
        game.Slide(SlideDirection.Right);
        game.Undo();
        int[] afterFirstMove = game.Cells.ToArray();

        Assert.False(game.CanUndo);
        Assert.False(game.Undo());

        Assert.Equal(afterFirstMove, game.Cells);
        Assert.True(game.Slide(SlideDirection.Right));
        Assert.True(game.CanUndo); // available again after the next move
    }

    [Fact]
    public void Undo_is_not_available_before_the_first_move()
    {
        var game = Game(WithFirstRow(2, 2, 0, 0));

        Assert.False(game.CanUndo);
        Assert.False(game.Undo());
    }

    [Fact]
    public void A_move_that_changes_nothing_leaves_undo_as_it_was()
    {
        // The new tile lands at the left edge of the second row, so sliding left again moves nothing.
        var game = Game(WithFirstRow(0, 0, 2, 4), random: Scripted(2, 5));
        Assert.True(game.Slide(SlideDirection.Left));
        Assert.False(game.Slide(SlideDirection.Left));

        Assert.True(game.Undo());

        Assert.Equal(WithFirstRow(0, 0, 2, 4), game.Cells);
    }

    [Fact]
    public void Undo_after_a_loss_returns_to_playing()
    {
        int[] cells = FullWithNoEqualNeighbours.ToArray();
        (cells[0], cells[1], cells[2], cells[3]) = (0, 2, 4, 2);
        var game = Game(cells, target: 1024, random: Scripted(0, 0));
        game.Slide(SlideDirection.Left);
        Assert.Equal(PowerUpStatus.Lost, game.Status);

        Assert.True(game.Undo());

        Assert.Equal(cells, game.Cells);
        Assert.Equal(PowerUpStatus.Playing, game.Status);
    }

    [Fact]
    public void Undo_is_not_available_while_a_win_is_waiting_and_leaves_the_target_alone_afterwards()
    {
        var game = Game(WithFirstRow(512, 512, 0, 0), target: 1024);
        game.Slide(SlideDirection.Left);

        Assert.False(game.CanUndo);
        Assert.False(game.Undo());

        game.KeepGoing();
        Assert.True(game.Undo());
        Assert.Equal(2048, game.Target);
        Assert.Equal(PowerUpStatus.Playing, game.Status);
        Assert.Equal(512, game.HighestTile);
    }
}
