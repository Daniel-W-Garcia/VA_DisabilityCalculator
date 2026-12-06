using VACalculatorApp;

namespace VACalculator.Tests;

public class PowerUpSessionTests
{
    private sealed class MemoryStore : IPowerUpStore
    {
        public Dictionary<string, string> Values { get; } = [];
        public string? Get(string key) => Values.GetValueOrDefault(key);
        public void Set(string key, string value) => Values[key] = value;
    }

    private static readonly Func<int, int> LastCellAndATwo = PowerUpGameTests.LastCellAndATwo;

    private static readonly int[] TwoTwosAtTheEnd = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2];

    private static MemoryStore StoreWithGame(int[] cells, int target, int score = 0)
    {
        var store = new MemoryStore();
        store.Set("powerup.game", PowerUpGame.FromCells(cells, score, target, LastCellAndATwo).Save());
        return store;
    }

    [Fact]
    public void A_first_session_starts_a_game_at_1024()
    {
        var session = new PowerUpSession(new MemoryStore(), LastCellAndATwo);

        Assert.Equal(1024, session.ChosenGoal);
        Assert.Equal(1024, session.Game.Target);
        Assert.Equal(TwoTwosAtTheEnd, session.Game.Cells);
        Assert.Equal(0, session.BestScore);
        Assert.Equal(2, session.BestTile);
    }

    [Fact]
    public void A_second_session_continues_the_saved_game()
    {
        var store = new MemoryStore();
        var first = new PowerUpSession(store, LastCellAndATwo);
        Assert.True(first.Slide(SlideDirection.Left));

        var second = new PowerUpSession(store, LastCellAndATwo);

        Assert.Equal(first.Game.Cells, second.Game.Cells);
        Assert.Equal(4, second.Game.Score);
        Assert.True(second.Game.CanUndo);
    }

    [Fact]
    public void A_game_that_was_never_moved_is_still_there_next_time()
    {
        var store = new MemoryStore();
        int[] first = new PowerUpSession(store, PowerUpGameTests.Scripted(3, 5, 7, 0)).Game.Cells.ToArray();

        var second = new PowerUpSession(store, LastCellAndATwo);

        Assert.Equal(first, second.Game.Cells);
    }

    [Fact]
    public void A_damaged_save_starts_a_new_game_and_replaces_it()
    {
        var store = new MemoryStore();
        store.Set("powerup.game", "garbage");

        var session = new PowerUpSession(store, LastCellAndATwo);

        Assert.Equal(TwoTwosAtTheEnd, session.Game.Cells);
        Assert.Equal(0, session.Game.Score);
        Assert.NotNull(PowerUpGame.TryRestore(store.Get("powerup.game"), LastCellAndATwo));
    }

    [Fact]
    public void Best_score_and_best_tile_follow_the_game_and_survive_a_new_game_and_a_new_session()
    {
        var store = new MemoryStore();
        var session = new PowerUpSession(store, LastCellAndATwo);
        session.Slide(SlideDirection.Left);
        Assert.Equal(4, session.BestScore);
        Assert.Equal(4, session.BestTile);

        session.NewGame();
        Assert.Equal(0, session.Game.Score);
        Assert.Equal(4, session.BestScore);

        var later = new PowerUpSession(store, LastCellAndATwo);
        Assert.Equal(4, later.BestScore);
        Assert.Equal(4, later.BestTile);
    }

    [Fact]
    public void A_move_that_changes_nothing_is_not_saved_as_a_move()
    {
        var store = StoreWithGame([2, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], target: 1024);
        var session = new PowerUpSession(store, PowerUpGameTests.Scripted());
        string before = store.Get("powerup.game")!;

        Assert.False(session.Slide(SlideDirection.Left));

        Assert.Equal(before, store.Get("powerup.game"));
    }

    [Fact]
    public void Undo_does_not_lower_the_records_and_is_saved()
    {
        var store = new MemoryStore();
        var session = new PowerUpSession(store, LastCellAndATwo);
        session.Slide(SlideDirection.Left);

        Assert.True(session.Undo());

        Assert.Equal(0, session.Game.Score);
        Assert.Equal(4, session.BestScore);
        Assert.Equal(4, session.BestTile);
        Assert.Equal(TwoTwosAtTheEnd, new PowerUpSession(store, LastCellAndATwo).Game.Cells);
    }

    [Fact]
    public void Keep_going_does_not_change_the_chosen_goal_and_a_new_game_uses_it()
    {
        var store = StoreWithGame([512, 512, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], target: 1024);
        var session = new PowerUpSession(store, LastCellAndATwo);
        session.Slide(SlideDirection.Left);
        Assert.Equal(PowerUpStatus.Won, session.Game.Status);

        session.KeepGoing();
        Assert.Equal(2048, session.Game.Target);
        Assert.Equal(1024, session.ChosenGoal);
        Assert.Equal(2048, new PowerUpSession(store, LastCellAndATwo).Game.Target); // the raised target is saved with the game

        session.NewGame();
        Assert.Equal(1024, session.Game.Target);
    }

    [Fact]
    public void Choosing_a_goal_sets_the_target_and_is_remembered()
    {
        var store = new MemoryStore();
        var session = new PowerUpSession(store, LastCellAndATwo);

        session.ChooseGoal(4096);
        Assert.Equal(4096, session.ChosenGoal);
        Assert.Equal(4096, session.Game.Target);

        var later = new PowerUpSession(store, LastCellAndATwo);
        Assert.Equal(4096, later.ChosenGoal);
        Assert.Equal(4096, later.Game.Target);
        later.NewGame();
        Assert.Equal(4096, later.Game.Target);
    }

    [Fact]
    public void Choosing_endless_is_remembered()
    {
        var store = new MemoryStore();
        new PowerUpSession(store, LastCellAndATwo).ChooseGoal(PowerUpGame.Endless);

        Assert.Equal(PowerUpGame.Endless, new PowerUpSession(store, LastCellAndATwo).ChosenGoal);
    }

    [Fact]
    public void Choosing_a_goal_the_board_already_meets_is_a_win()
    {
        var store = StoreWithGame([2048, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], target: PowerUpGame.Endless);
        var session = new PowerUpSession(store, LastCellAndATwo);

        session.ChooseGoal(1024);

        Assert.Equal(PowerUpStatus.Won, session.Game.Status);
        Assert.Equal(1024, session.ChosenGoal);
    }

    [Fact]
    public void A_goal_that_is_not_on_the_list_is_refused_and_nothing_changes()
    {
        var session = new PowerUpSession(new MemoryStore(), LastCellAndATwo);

        Assert.Throws<ArgumentException>(() => session.ChooseGoal(512));

        Assert.Equal(1024, session.ChosenGoal);
        Assert.Equal(1024, session.Game.Target);
    }

    [Theory]
    [InlineData("banana", "-5", "3")]
    [InlineData("512", "lots", "")]
    [InlineData("", "99999999999999", "262144")]
    public void Bad_stored_settings_and_records_are_ignored(string goal, string bestScore, string bestTile)
    {
        var store = new MemoryStore();
        store.Set("powerup.goal", goal);
        store.Set("powerup.bestScore", bestScore);
        store.Set("powerup.bestTile", bestTile);

        var session = new PowerUpSession(store, LastCellAndATwo);

        Assert.Equal(1024, session.ChosenGoal);
        Assert.Equal(0, session.BestScore);
        Assert.Equal(2, session.BestTile); // the new game's own highest tile
    }

    // ---- Asking before a game is thrown away ----

    [Fact]
    public void A_game_with_a_score_is_not_thrown_away_without_asking()
    {
        var session = new PowerUpSession(StoreWithGame(PowerUpGameTests.WithFirstRow(2, 2, 0, 0), 1024, score: 40), LastCellAndATwo);

        Assert.True(session.NewGameNeedsConfirmation);
    }

    [Fact]
    public void A_won_game_is_not_thrown_away_without_asking()
    {
        var session = new PowerUpSession(StoreWithGame(PowerUpGameTests.WithFirstRow(1024, 2, 0, 0), 1024, score: 9000), LastCellAndATwo);

        Assert.Equal(PowerUpStatus.Won, session.Game.Status);
        Assert.True(session.NewGameNeedsConfirmation);
    }

    [Fact]
    public void A_lost_game_or_one_with_no_score_is_replaced_without_asking()
    {
        var lost = new PowerUpSession(StoreWithGame(PowerUpGameTests.FullWithNoEqualNeighbours, 1024, score: 300), LastCellAndATwo);
        var fresh = new PowerUpSession(new MemoryStore(), LastCellAndATwo);

        Assert.Equal(PowerUpStatus.Lost, lost.Game.Status);
        Assert.False(lost.NewGameNeedsConfirmation);
        Assert.False(fresh.NewGameNeedsConfirmation);
    }

    [Fact]
    public void A_stored_best_score_no_board_could_reach_is_ignored()
    {
        var store = new MemoryStore();
        store.Set("powerup.bestScore", (PowerUpGame.LargestScore + 1).ToString());

        var session = new PowerUpSession(store, LastCellAndATwo);

        Assert.Equal(0, session.BestScore);
    }

    [Fact]
    public void After_keeping_going_the_goal_now_shown_can_be_made_the_chosen_goal()
    {
        var session = new PowerUpSession(StoreWithGame(PowerUpGameTests.WithFirstRow(1024, 2, 0, 0), 1024, score: 9000), LastCellAndATwo);
        session.KeepGoing();
        Assert.Equal(2048, session.Game.Target);
        Assert.Equal(1024, session.ChosenGoal);

        session.ChooseGoal(2048);

        Assert.Equal(2048, session.ChosenGoal);
        Assert.Equal(2048, session.Game.Target);
    }
}
