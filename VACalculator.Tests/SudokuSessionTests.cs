using VACalculatorApp;

namespace VACalculator.Tests;

internal sealed class MemoryGameStore : IGameStore
{
    public Dictionary<string, string> Values { get; } = new();
    public string? Get(string key) => Values.GetValueOrDefault(key);
    public void Set(string key, string value) => Values[key] = value;
}

public class SudokuSessionTests
{
    private const int A = 2, B = 3; // empty cells of the test puzzle; their answers are 4 and 6

    private static SudokuPuzzle Puzzle(SudokuLevel level = SudokuLevel.Easy) =>
        new(SudokuGameTests.Givens, SudokuGameTests.Answer, level);

    /// <summary>Starts the test puzzle and fills in every cell but one, taking this long over it.</summary>
    private static void PlayAllButOne(SudokuSession session, SudokuLevel level, double seconds)
    {
        session.Start(Puzzle(level));
        for (int cell = 0; cell < 81; cell++)
        {
            if (SudokuGameTests.Givens[cell] == 0 && cell != A) session.Place(cell, SudokuGameTests.Answer[cell]);
        }
        session.AddTime(TimeSpan.FromSeconds(seconds));
    }

    private static SudokuChange Solve(SudokuSession session, SudokuLevel level, double seconds)
    {
        PlayAllButOne(session, level, seconds);
        return session.Place(A, 4);
    }

    [Fact]
    public void The_first_time_there_is_no_game_the_level_is_easy_and_the_timer_is_hidden()
    {
        var session = new SudokuSession(new MemoryGameStore());

        Assert.Null(session.Game);
        Assert.Equal(SudokuLevel.Easy, session.Level);
        Assert.False(session.ShowTimer);
        Assert.All(Enum.GetValues<SudokuLevel>(), level => Assert.Null(session.BestTime(level)));
    }

    [Fact]
    public void Without_a_game_nothing_can_be_changed_and_nothing_breaks()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);

        Assert.Equal(SudokuChange.Nothing, session.Place(A, 4));
        Assert.Equal(SudokuChange.Nothing, session.Erase(A));
        Assert.Equal(SudokuChange.Nothing, session.ToggleNote(A, 4));
        Assert.Equal(SudokuChange.Nothing, session.Undo());
        session.AddTime(TimeSpan.FromSeconds(5));
        session.AnswerSolved();
        session.Save();

        Assert.Null(session.Game);
        Assert.Null(new SudokuSession(store).Game);
    }

    [Fact]
    public void A_started_puzzle_is_there_the_next_time_with_its_level()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);

        session.Start(Puzzle(SudokuLevel.Hard));

        Assert.Equal(SudokuLevel.Hard, session.Level);
        var next = new SudokuSession(store);
        Assert.NotNull(next.Game);
        Assert.Equal(SudokuGameTests.Givens, next.Game.Cells);
        Assert.Equal(SudokuLevel.Hard, next.Game.Level);
        Assert.Equal(SudokuLevel.Hard, next.Level);
    }

    [Fact]
    public void Every_change_is_saved_as_it_is_made()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        session.Start(Puzzle());

        Assert.Equal(SudokuChange.Changed, session.Place(A, 4));
        Assert.Equal(4, new SudokuSession(store).Game!.Cells[A]);

        Assert.Equal(SudokuChange.Changed, session.ToggleNote(B, 7));
        Assert.Equal(1 << 6, new SudokuSession(store).Game!.Notes(B));

        Assert.Equal(SudokuChange.Changed, session.Erase(B));
        Assert.Equal(0, new SudokuSession(store).Game!.Notes(B));

        Assert.Equal(SudokuChange.Changed, session.Undo());
        Assert.Equal(SudokuChange.Changed, session.Undo());
        SudokuGame saved = new SudokuSession(store).Game!;
        Assert.Equal(4, saved.Cells[A]);
        Assert.Equal(0, saved.Notes(B));
        Assert.True(saved.CanUndo);
    }

    [Fact]
    public void Time_is_kept_when_the_session_is_saved()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        session.Start(Puzzle());

        session.AddTime(TimeSpan.FromSeconds(42));
        Assert.Equal(TimeSpan.Zero, new SudokuSession(store).Game!.Elapsed);

        session.Save();
        Assert.Equal(TimeSpan.FromSeconds(42), new SudokuSession(store).Game!.Elapsed);
    }

    [Fact]
    public void A_new_puzzle_replaces_the_one_in_progress()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        session.Start(Puzzle(SudokuLevel.Hard));
        session.Place(A, 4);

        session.Start(Puzzle(SudokuLevel.Medium));

        Assert.False(session.Game!.HasPlayerMarks);
        Assert.Equal(SudokuLevel.Medium, session.Level);
        Assert.False(new SudokuSession(store).Game!.HasPlayerMarks);
    }

    [Fact]
    public void The_timer_choice_is_remembered()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);

        session.SetShowTimer(true);
        Assert.True(session.ShowTimer);
        Assert.True(new SudokuSession(store).ShowTimer);

        session.SetShowTimer(false);
        Assert.False(new SudokuSession(store).ShowTimer);
    }

    [Theory]
    [InlineData("sudoku.showTimer", "yes")]
    [InlineData("sudoku.showTimer", "")]
    [InlineData("sudoku.showTimer", "2")]
    [InlineData("sudoku.showTimer", "true")]
    [InlineData("sudoku.level", "3")]
    [InlineData("sudoku.level", "x")]
    [InlineData("sudoku.level", "")]
    [InlineData("sudoku.level", "-1")]
    [InlineData("sudoku.level", " 1")]
    [InlineData("sudoku.best.easy", "-1")]
    [InlineData("sudoku.best.easy", "abc")]
    [InlineData("sudoku.best.easy", "")]
    [InlineData("sudoku.best.easy", "360000")]
    [InlineData("sudoku.best.easy", "1.5")]
    [InlineData("sudoku.best.easy", "99999999999999999999")]
    [InlineData("sudoku.game", "garbage")]
    public void A_stored_value_that_makes_no_sense_falls_back_to_the_default(string key, string value)
    {
        var store = new MemoryGameStore();
        store.Set(key, value);

        var session = new SudokuSession(store);

        Assert.Null(session.Game);
        Assert.Equal(SudokuLevel.Easy, session.Level);
        Assert.False(session.ShowTimer);
        Assert.Null(session.BestTime(SudokuLevel.Easy));
    }

    [Fact]
    public void A_damaged_game_is_dropped_but_the_settings_and_records_are_kept()
    {
        var store = new MemoryGameStore();
        var first = new SudokuSession(store);
        Solve(first, SudokuLevel.Medium, 90);
        first.SetShowTimer(true);
        store.Set("sudoku.game", store.Get("sudoku.game")![..100]);

        var session = new SudokuSession(store);

        Assert.Null(session.Game);
        Assert.Equal(SudokuLevel.Medium, session.Level);
        Assert.True(session.ShowTimer);
        Assert.Equal(TimeSpan.FromSeconds(90), session.BestTime(SudokuLevel.Medium));
    }

    [Fact]
    public void The_stored_values_are_plain_text_under_these_keys()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        Solve(session, SudokuLevel.Hard, 61.7);
        session.SetShowTimer(true);

        Assert.Equal("2", store.Get("sudoku.level"));
        Assert.Equal("1", store.Get("sudoku.showTimer"));
        Assert.Equal("61", store.Get("sudoku.best.hard"));
        Assert.Null(store.Get("sudoku.best.easy"));
        Assert.Null(store.Get("sudoku.best.medium"));
        Assert.Equal(session.Game!.Save(), store.Get("sudoku.game"));
    }

    [Fact]
    public void Solving_a_puzzle_records_the_best_time_for_its_level_only_even_with_the_timer_hidden()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        Assert.False(session.ShowTimer);

        Assert.Equal(SudokuChange.Solved, Solve(session, SudokuLevel.Medium, 125.4));

        Assert.Equal(TimeSpan.FromSeconds(125), session.BestTime(SudokuLevel.Medium));
        Assert.Null(session.BestTime(SudokuLevel.Easy));
        Assert.Null(session.BestTime(SudokuLevel.Hard));
        Assert.True(session.Game!.BestTime);

        var next = new SudokuSession(store);
        Assert.Equal(TimeSpan.FromSeconds(125), next.BestTime(SudokuLevel.Medium));
        Assert.True(next.Game!.IsSolved);
        Assert.True(next.Game.BestTime);
    }

    [Fact]
    public void Only_a_faster_solve_becomes_the_best_time()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        Solve(session, SudokuLevel.Easy, 100);

        Solve(session, SudokuLevel.Easy, 140);
        Assert.Equal(TimeSpan.FromSeconds(100), session.BestTime(SudokuLevel.Easy));
        Assert.False(session.Game!.BestTime);

        Solve(session, SudokuLevel.Easy, 100.9); // shows as 1:40, the same as the record
        Assert.Equal(TimeSpan.FromSeconds(100), session.BestTime(SudokuLevel.Easy));
        Assert.False(session.Game!.BestTime);

        Solve(session, SudokuLevel.Easy, 99);
        Assert.Equal(TimeSpan.FromSeconds(99), session.BestTime(SudokuLevel.Easy));
        Assert.True(session.Game!.BestTime);
        Assert.Equal(TimeSpan.FromSeconds(99), new SudokuSession(store).BestTime(SudokuLevel.Easy));
    }

    [Fact]
    public void A_full_wrong_grid_records_nothing()
    {
        var session = new SudokuSession(new MemoryGameStore());
        PlayAllButOne(session, SudokuLevel.Easy, 50);

        Assert.Equal(SudokuChange.FullButWrong, session.Place(A, 1));

        Assert.Null(session.BestTime(SudokuLevel.Easy));
        Assert.False(session.Game!.BestTime);
    }

    [Fact]
    public void Answering_the_solved_message_is_remembered()
    {
        var store = new MemoryGameStore();
        var session = new SudokuSession(store);
        Solve(session, SudokuLevel.Easy, 30);
        Assert.False(new SudokuSession(store).Game!.SolvedAnswered);

        session.AnswerSolved();

        Assert.True(session.Game!.SolvedAnswered);
        Assert.True(new SudokuSession(store).Game!.SolvedAnswered);
    }
}
