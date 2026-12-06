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

    internal static int[] WithFirstRow(params int[] row) => [.. row, .. new int[12]];

    internal static int[] WithFirstColumn(params int[] column)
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

    internal static readonly int[] FullWithNoEqualNeighbours =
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
    public void A_full_board_whose_only_equal_pair_is_one_above_the_other_is_not_lost()
    {
        var game = Game(
        [
            2, 4, 2, 4,
            4, 2, 4, 2,
            2, 4, 2, 8,
            4, 2, 4, 8,
        ]);

        Assert.Equal(PowerUpStatus.Playing, game.Status);
        Assert.True(game.Slide(SlideDirection.Down));
    }

    [Fact]
    public void A_full_board_whose_only_equal_pair_is_side_by_side_is_not_lost()
    {
        var game = Game(
        [
            2, 4, 2, 4,
            4, 2, 4, 2,
            2, 4, 2, 4,
            4, 2, 8, 8,
        ]);

        Assert.Equal(PowerUpStatus.Playing, game.Status);
        Assert.True(game.Slide(SlideDirection.Right));
    }

    [Fact]
    public void The_last_cell_of_a_row_is_not_a_neighbour_of_the_first_cell_of_the_next_row()
    {
        var game = Game(
        [
            2, 4, 2, 8,
            8, 2, 4, 2,
            2, 4, 2, 4,
            4, 2, 4, 2,
        ]);

        Assert.Equal(PowerUpStatus.Lost, game.Status);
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

    // ---- Saving ----

    private const string EmptyRow = "0,0,0,0";

    private static string Saved(string firstRow, int target = 1024, int score = 0, string undo = "", string version = "1") =>
        $"{version};{target};{score};{firstRow},{EmptyRow},{EmptyRow},{EmptyRow};{undo}";

    [Fact]
    public void A_saved_game_is_restored_exactly()
    {
        var game = Game(WithFirstRow(2, 2, 4, 0), score: 10, target: 2048);
        game.Slide(SlideDirection.Left);

        PowerUpGame? restored = PowerUpGame.TryRestore(game.Save(), LastCellAndATwo);

        Assert.NotNull(restored);
        Assert.Equal(game.Cells, restored.Cells);
        Assert.Equal(14, restored.Score);
        Assert.Equal(2048, restored.Target);
        Assert.Equal(PowerUpStatus.Playing, restored.Status);
        Assert.True(restored.CanUndo);

        restored.Undo();
        Assert.Equal(WithFirstRow(2, 2, 4, 0), restored.Cells);
        Assert.Equal(10, restored.Score);
    }

    [Fact]
    public void A_game_with_nothing_to_undo_is_restored_with_nothing_to_undo()
    {
        PowerUpGame? restored = PowerUpGame.TryRestore(Game(WithFirstRow(2, 4, 0, 0)).Save(), LastCellAndATwo);

        Assert.NotNull(restored);
        Assert.False(restored.CanUndo);
    }

    [Fact]
    public void The_save_is_one_line_in_a_known_form()
    {
        var game = Game(WithFirstRow(2, 2, 0, 0), target: 1024);
        game.Slide(SlideDirection.Left);

        Assert.Equal(
            "1;1024;4;4,0,0,0,0,0,0,0,0,0,0,0,0,0,0,2;0:2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0",
            game.Save());
    }

    [Fact]
    public void A_waiting_win_is_restored_as_waiting()
    {
        PowerUpGame? restored = PowerUpGame.TryRestore(Saved("1024,2,0,0", target: 1024, score: 9000), LastCellAndATwo);

        Assert.NotNull(restored);
        Assert.Equal(PowerUpStatus.Won, restored.Status);
    }

    [Fact]
    public void A_lost_game_is_restored_as_lost_and_can_still_be_undone()
    {
        int[] cells = FullWithNoEqualNeighbours.ToArray();
        (cells[0], cells[1], cells[2], cells[3]) = (0, 2, 4, 2);
        var game = Game(cells, target: 1024, random: Scripted(0, 0));
        game.Slide(SlideDirection.Left);

        PowerUpGame? restored = PowerUpGame.TryRestore(game.Save(), LastCellAndATwo);

        Assert.NotNull(restored);
        Assert.Equal(PowerUpStatus.Lost, restored.Status);
        Assert.True(restored.Undo());
        Assert.Equal(cells, restored.Cells);
    }

    public static TheoryData<string?> DamagedSaves => new()
    {
        null,
        "",
        "garbage",
        "1;1024;0",                                             // cut short
        "1;1024;0;2,2,0,0;",                                    // four cells
        Saved("2,2,0,0") + ";extra",                            // an extra part
        Saved("2,2,0,0", version: "2"),                         // another version
        Saved("2,3,0,0"),                                       // not a power of two
        Saved("2,1,0,0"),                                       // 1 is not a tile
        Saved("2,-2,0,0"),
        Saved("2,x,0,0"),
        Saved("2,2.0,0,0"),
        Saved("0,0,0,0"),                                       // no tiles at all: no move would ever be possible
        Saved("262144,2,0,0"),                                  // larger than any tile the board can hold
        Saved("2,2,0,0", score: -4),
        Saved("2,2,0,0", target: 512),                          // not one of the goals
        "1;1024;99999999999;2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0;",  // score too large to be a number we keep
        Saved("4,0,0,0", score: 4, undo: "0:2,2"),              // undo board cut short
        Saved("4,0,0,0", score: 4, undo: "8:2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0"), // undo score above the score
        Saved("4,0,0,0", score: 4, undo: "0:2,3,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),
        Saved("4,0,0,0", score: 4, undo: "nonsense"),
        Saved("2,2,0,0,0"),                                     // seventeen cells
        " " + Saved("2,2,0,0"),
        Saved("2, 2,0,0"),
        Saved("2,2,0,0", score: PowerUpGame.LargestScore + 1),  // more than any board can score
        Saved("131072,131072,0,0"),                             // the board has room for only one of these
        // What can be taken back must be the board this one came from: one slide, its score, and one new 2 or 4.
        Saved("4,0,0,0", score: 4, undo: "0:" + TwoTwos),       // no new tile
        Saved("4,8,0,0", score: 4, undo: "0:" + TwoTwos),       // the new tile is an 8
        Saved("4,2,0,0", score: 8, undo: "0:" + TwoTwos),       // the move was worth 4, not 8
        Saved("4,2,2,0", score: 4, undo: "0:" + TwoTwos),       // two new tiles
        Saved("512,2,0,0", score: 10, undo: "0:2048,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0"), // a different game altogether
        Saved("4,2,0,0", score: 4, undo: "4:4,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0"),       // nothing moved
    };

    private const string TwoTwos = "2,2,0,0,0,0,0,0,0,0,0,0,0,0,0,0";

    [Fact]
    public void A_save_with_a_real_move_to_take_back_is_accepted()
    {
        // 2 2 . . slid left is 4 . . . for 4 points; then a 2 appeared beside it.
        PowerUpGame? game = PowerUpGame.TryRestore(Saved("4,2,0,0", score: 4, undo: "0:" + TwoTwos), LastCellAndATwo);

        Assert.NotNull(game);
        Assert.True(game.Undo());
        Assert.Equal(WithFirstRow(2, 2, 0, 0), game.Cells);
        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void Every_save_made_during_real_play_is_restored_exactly()
    {
        SlideDirection[] directions = [SlideDirection.Left, SlideDirection.Up, SlideDirection.Right, SlideDirection.Down];

        for (int seed = 1; seed <= 40; seed++)
        {
            var random = new Random(seed);
            var game = new PowerUpGame(1024, random.Next);

            for (int step = 0; step < 1500 && game.Status != PowerUpStatus.Lost; step++)
            {
                int roll = random.Next(100);
                if (roll < 5) game.Undo();
                else if (roll < 8) game.SetTarget(PowerUpGame.Goals[random.Next(PowerUpGame.Goals.Count)]);
                else game.Slide(directions[random.Next(4)]);
                if (game.Status == PowerUpStatus.Won && random.Next(2) == 0) game.KeepGoing();

                string saved = game.Save();
                PowerUpGame? restored = PowerUpGame.TryRestore(saved, random.Next);

                Assert.True(restored is not null, $"seed {seed}, step {step}: refused {saved}");
                Assert.Equal(saved, restored.Save());
                Assert.Equal(game.CanUndo, restored.CanUndo);
            }
        }
    }

    [Fact]
    public void Taking_a_move_back_never_ends_the_game()
    {
        SlideDirection[] directions = [SlideDirection.Left, SlideDirection.Up, SlideDirection.Right, SlideDirection.Down];
        var random = new Random(7);

        for (int round = 0; round < 30; round++)
        {
            var game = new PowerUpGame(PowerUpGame.Endless, random.Next);
            for (int step = 0; step < 800 && game.Status != PowerUpStatus.Lost; step++)
            {
                game.Slide(directions[random.Next(4)]);
                if (random.Next(10) == 0 && game.Undo()) Assert.Equal(PowerUpStatus.Playing, game.Status);
            }
        }
    }

    [Fact]
    public void A_score_above_the_most_a_board_can_reach_is_refused()
    {
        Assert.Equal(3_932_164, PowerUpGame.LargestScore);
        Assert.Equal(PowerUpGame.LargestScore, Game(WithFirstRow(2, 2, 0, 0), score: PowerUpGame.LargestScore).Score);
        Assert.Throws<ArgumentException>(() => Game(WithFirstRow(2, 2, 0, 0), score: PowerUpGame.LargestScore + 1));
    }

    [Fact]
    public void A_board_with_two_of_the_largest_tile_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Game(WithFirstRow(131072, 131072, 0, 0)));
        Assert.Equal(131072, Game(WithFirstRow(131072, 65536, 65536, 0)).HighestTile);
    }

    [Theory]
    [MemberData(nameof(DamagedSaves))]
    public void Damaged_saves_are_refused(string? saved)
    {
        Assert.Null(PowerUpGame.TryRestore(saved, LastCellAndATwo));
    }

    [Fact]
    public void A_board_with_no_tiles_or_a_tile_too_large_for_the_board_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Game(new int[16]));
        Assert.Throws<ArgumentException>(() => Game(WithFirstRow(262144, 2, 0, 0)));
        Assert.Equal(131072, Game(WithFirstRow(131072, 2, 0, 0)).HighestTile);
    }

    // ---- Where each tile went (what the screen animates) ----

    private static (int From, int To)[] Moves(PowerUpGame game) => game.LastMoves.Select(move => (move.From, move.To)).ToArray();

    [Fact]
    public void A_slide_reports_where_each_tile_went()
    {
        var game = Game(WithFirstRow(0, 2, 0, 4));

        game.Slide(SlideDirection.Left);

        Assert.Equal([(1, 0), (3, 1)], Moves(game));
    }

    [Fact]
    public void Two_tiles_that_merge_both_end_in_the_same_cell()
    {
        var game = Game(WithFirstRow(2, 2, 4, 4));

        game.Slide(SlideDirection.Left);

        Assert.Equal([(0, 0), (1, 0), (2, 1), (3, 1)], Moves(game));
    }

    [Fact]
    public void A_tile_that_stays_where_it_is_is_reported_too()
    {
        var game = Game(WithFirstRow(8, 0, 0, 2));

        game.Slide(SlideDirection.Left);

        Assert.Equal([(0, 0), (3, 1)], Moves(game));
    }

    [Theory]
    [InlineData(SlideDirection.Right, 0, 3)]
    [InlineData(SlideDirection.Down, 0, 12)]
    [InlineData(SlideDirection.Up, 0, 0)]
    public void Tiles_are_followed_in_every_direction(SlideDirection direction, int from, int to)
    {
        // A 2 in the top left corner and a 4 in the bottom right, so every direction moves something.
        int[] cells = new int[16];
        cells[0] = 2;
        cells[15] = 4;
        var game = Game(cells, random: Scripted(5, 5));

        Assert.True(game.Slide(direction));

        Assert.Contains((from, to), Moves(game));
        Assert.Equal(2, game.LastMoves.Count);
    }

    [Fact]
    public void A_game_that_has_not_moved_or_has_taken_its_move_back_reports_nothing()
    {
        var game = Game(WithFirstRow(0, 2, 0, 4));
        Assert.Empty(game.LastMoves);

        game.Slide(SlideDirection.Left);
        Assert.NotEmpty(game.LastMoves);

        game.Undo();
        Assert.Empty(game.LastMoves);
    }

    [Fact]
    public void A_slide_that_changes_nothing_leaves_the_last_report_alone()
    {
        // The new tile appears at the left edge of the second row, so a second slide left moves nothing.
        var game = Game(WithFirstRow(0, 2, 0, 4), random: Scripted(2, 5));
        game.Slide(SlideDirection.Left);
        var before = Moves(game);

        Assert.False(game.Slide(SlideDirection.Left));

        Assert.Equal(before, Moves(game));
    }

    [Fact]
    public void The_reported_moves_account_for_every_tile_on_the_new_board()
    {
        SlideDirection[] directions = [SlideDirection.Left, SlideDirection.Up, SlideDirection.Right, SlideDirection.Down];
        var random = new Random(11);

        for (int round = 0; round < 20; round++)
        {
            var game = new PowerUpGame(PowerUpGame.Endless, random.Next);
            for (int step = 0; step < 600 && game.Status != PowerUpStatus.Lost; step++)
            {
                int[] before = game.Cells.ToArray();
                if (!game.Slide(directions[random.Next(4)])) continue;

                // Every tile that was on the board is reported once, from its own cell.
                Assert.Equal(
                    Enumerable.Range(0, 16).Where(index => before[index] != 0),
                    game.LastMoves.Select(move => move.From).Order());

                // Each cell now holds what arrived in it; the one cell nothing arrived in that is not empty is the new tile.
                for (int cell = 0; cell < 16; cell++)
                {
                    int arrived = game.LastMoves.Where(move => move.To == cell).Sum(move => before[move.From]);
                    if (cell == game.LastSpawnIndex) Assert.Equal(0, arrived);
                    else Assert.Equal(game.Cells[cell], arrived);
                    Assert.True(game.LastMoves.Count(move => move.To == cell) <= 2);
                }
            }
        }
    }
}
