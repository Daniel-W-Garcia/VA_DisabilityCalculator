using VACalculatorApp;

namespace VACalculator.Tests;

public class SudokuGameTests
{
    internal static readonly int[] Givens = SudokuSolverTests.Grid(SudokuSolverTests.Puzzle);
    internal static readonly int[] Answer = SudokuSolverTests.Grid(SudokuSolverTests.Solution);

    // In the test puzzle cell 0 is a given 5. Cells 2, 3 and 5 start empty; their answers are 4, 6 and 8.
    private const int Given = 0, A = 2, B = 3, C = 5;

    internal static SudokuGame Game(SudokuLevel level = SudokuLevel.Easy) => SudokuGame.Start(Givens, level);

    /// <summary>Fills in the right number everywhere except the cells named.</summary>
    internal static SudokuGame FilledExcept(params int[] left)
    {
        SudokuGame game = Game();
        for (int cell = 0; cell < 81; cell++)
        {
            if (Givens[cell] == 0 && !left.Contains(cell)) Assert.Equal(SudokuChange.Changed, game.Place(cell, Answer[cell]));
        }
        return game;
    }

    private static int Note(params int[] digits) => digits.Sum(digit => 1 << (digit - 1));

    // --- Starting ---

    [Fact]
    public void A_new_game_shows_the_givens_and_nothing_else()
    {
        SudokuGame game = Game(SudokuLevel.Medium);

        Assert.Equal(Givens, game.Cells);
        Assert.Equal(SudokuLevel.Medium, game.Level);
        Assert.True(game.IsGiven(Given));
        Assert.False(game.IsGiven(A));
        Assert.All(Enumerable.Range(0, 81), cell => Assert.Equal(0, game.Notes(cell)));
        Assert.False(game.IsFull);
        Assert.False(game.IsSolved);
        Assert.False(game.CanUndo);
        Assert.False(game.HasPlayerMarks);
        Assert.Equal(TimeSpan.Zero, game.Elapsed);
        Assert.False(game.BestTime);
        Assert.False(game.SolvedAnswered);
    }

    [Fact]
    public void A_game_keeps_its_own_copy_of_the_givens()
    {
        int[] givens = (int[])Givens.Clone();
        SudokuGame game = SudokuGame.Start(givens, SudokuLevel.Easy);

        givens[A] = 9;

        Assert.Equal(0, game.Cells[A]);
        Assert.False(game.IsGiven(A));
    }

    [Fact]
    public void A_game_cannot_start_from_givens_that_are_not_a_puzzle()
    {
        int[] broken = (int[])Givens.Clone();
        broken[A] = 5; // a second 5 in the first row

        Assert.Throws<ArgumentException>(() => SudokuGame.Start(new int[81], SudokuLevel.Easy)); // many solutions
        Assert.Throws<ArgumentException>(() => SudokuGame.Start(broken, SudokuLevel.Easy));
        Assert.Throws<ArgumentException>(() => SudokuGame.Start(Givens.Take(80).ToArray(), SudokuLevel.Easy));
        Assert.Throws<ArgumentException>(() => SudokuGame.Start(Answer, SudokuLevel.Easy)); // nothing left to do
    }

    // --- Numbers ---

    [Fact]
    public void A_number_can_be_placed_replaced_and_erased()
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Changed, game.Place(A, 4));
        Assert.Equal(4, game.Cells[A]);
        Assert.True(game.HasPlayerMarks);
        Assert.True(game.CanUndo);
        Assert.Equal(A, game.LastChangedCell);

        Assert.Equal(SudokuChange.Changed, game.Place(A, 9));
        Assert.Equal(9, game.Cells[A]);

        Assert.Equal(SudokuChange.Changed, game.Erase(A));
        Assert.Equal(0, game.Cells[A]);
        Assert.False(game.HasPlayerMarks);
    }

    [Fact]
    public void Placing_the_number_a_cell_already_holds_changes_nothing()
    {
        SudokuGame game = Game();
        game.Place(A, 4);

        Assert.Equal(SudokuChange.Nothing, game.Place(A, 4));

        Assert.Equal(SudokuChange.Changed, game.Undo());
        Assert.Equal(0, game.Cells[A]);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void A_given_cannot_be_changed_erased_or_noted()
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Nothing, game.Place(Given, 1));
        Assert.Equal(SudokuChange.Nothing, game.Place(Given, 5));
        Assert.Equal(SudokuChange.Nothing, game.Erase(Given));
        Assert.Equal(SudokuChange.Nothing, game.ToggleNote(Given, 1));

        Assert.Equal(5, game.Cells[Given]);
        Assert.Equal(0, game.Notes(Given));
        Assert.False(game.CanUndo);
        Assert.False(game.HasPlayerMarks);
    }

    [Theory]
    [InlineData(-1, 5)]
    [InlineData(81, 5)]
    [InlineData(A, 0)]
    [InlineData(A, 10)]
    [InlineData(A, -3)]
    public void A_cell_or_number_that_does_not_exist_changes_nothing(int cell, int digit)
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Nothing, game.Place(cell, digit));
        Assert.Equal(SudokuChange.Nothing, game.ToggleNote(cell, digit));
        if (cell != A) Assert.Equal(SudokuChange.Nothing, game.Erase(cell));
        Assert.Equal(Givens, game.Cells);
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void Erasing_an_empty_cell_changes_nothing()
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Nothing, game.Erase(A));
        Assert.False(game.CanUndo);
    }

    [Fact]
    public void A_number_that_breaks_a_rule_is_taken_like_any_other()
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Changed, game.Place(A, 5)); // the row already has a 5

        Assert.Equal(5, game.Cells[A]);
    }

    // --- Notes ---

    [Fact]
    public void Notes_are_added_and_removed_one_number_at_a_time()
    {
        SudokuGame game = Game();

        Assert.Equal(SudokuChange.Changed, game.ToggleNote(A, 1));
        Assert.Equal(SudokuChange.Changed, game.ToggleNote(A, 9));
        Assert.Equal(Note(1, 9), game.Notes(A));
        Assert.True(game.HasPlayerMarks);
        Assert.Equal(0, game.Cells[A]);

        Assert.Equal(SudokuChange.Changed, game.ToggleNote(A, 1));
        Assert.Equal(Note(9), game.Notes(A));

        Assert.Equal(SudokuChange.Changed, game.ToggleNote(A, 9));
        Assert.Equal(0, game.Notes(A));
        Assert.False(game.HasPlayerMarks);
    }

    [Fact]
    public void A_cell_holding_a_number_takes_no_notes()
    {
        SudokuGame game = Game();
        game.Place(A, 4);

        Assert.Equal(SudokuChange.Nothing, game.ToggleNote(A, 7));
        Assert.Equal(0, game.Notes(A));
    }

    [Fact]
    public void Erasing_a_cell_with_only_notes_clears_them()
    {
        SudokuGame game = Game();
        game.ToggleNote(A, 1);
        game.ToggleNote(A, 2);

        Assert.Equal(SudokuChange.Changed, game.Erase(A));
        Assert.Equal(0, game.Notes(A));
    }

    [Fact]
    public void Placing_a_number_clears_that_cells_notes_and_no_other_cells()
    {
        SudokuGame game = Game();
        game.ToggleNote(A, 4);
        game.ToggleNote(A, 6);
        game.ToggleNote(B, 4); // same row as A
        game.ToggleNote(C, 4);

        game.Place(A, 4);

        Assert.Equal(0, game.Notes(A));
        Assert.Equal(Note(4), game.Notes(B)); // the game does not tidy the player's notes
        Assert.Equal(Note(4), game.Notes(C));
    }

    // --- Undo ---

    [Fact]
    public void Undo_takes_back_every_kind_of_change_in_order_to_the_start()
    {
        SudokuGame game = Game();
        game.ToggleNote(A, 1);   // A: notes 1
        game.ToggleNote(A, 2);   // A: notes 1 2
        game.Place(A, 4);        // A: 4
        game.Place(A, 7);        // A: 7
        game.Place(B, 6);        // B: 6
        game.Erase(A);           // A: empty
        game.ToggleNote(A, 3);   // A: notes 3
        game.ToggleNote(A, 3);   // A: no notes
        game.ToggleNote(C, 8);   // C: notes 8
        game.Erase(C);           // C: no notes

        Assert.Equal(SudokuChange.Changed, game.Undo());
        Assert.Equal(Note(8), game.Notes(C));
        Assert.Equal(C, game.LastChangedCell);
        game.Undo();
        Assert.Equal(0, game.Notes(C));
        game.Undo();
        Assert.Equal(Note(3), game.Notes(A));
        game.Undo();
        Assert.Equal(0, game.Notes(A));
        game.Undo();
        Assert.Equal(7, game.Cells[A]);
        Assert.Equal(6, game.Cells[B]);
        game.Undo();
        Assert.Equal(0, game.Cells[B]);
        Assert.Equal(B, game.LastChangedCell);
        game.Undo();
        Assert.Equal(4, game.Cells[A]);
        game.Undo();
        Assert.Equal(0, game.Cells[A]);
        Assert.Equal(Note(1, 2), game.Notes(A));
        game.Undo();
        Assert.Equal(Note(1), game.Notes(A));
        Assert.True(game.CanUndo);
        game.Undo();

        Assert.False(game.CanUndo);
        Assert.False(game.HasPlayerMarks);
        Assert.Equal(Givens, game.Cells);
        Assert.Equal(SudokuChange.Nothing, game.Undo());
    }

    [Fact]
    public void Undo_remembers_the_last_two_thousand_changes()
    {
        SudokuGame game = Game();
        game.Place(B, 6);
        for (int change = 0; change < SudokuGame.MostUndoSteps; change++) game.ToggleNote(A, 1 + change % 9);

        int undone = 0;
        while (game.Undo() != SudokuChange.Nothing) undone++;

        Assert.Equal(2000, undone);
        Assert.Equal(6, game.Cells[B]); // the oldest change fell off the end
        Assert.Equal(0, game.Notes(A));
    }

    // --- Finishing ---

    [Fact]
    public void Filling_the_last_cell_correctly_solves_the_puzzle()
    {
        SudokuGame game = FilledExcept(A);
        Assert.False(game.IsFull);

        Assert.Equal(SudokuChange.Solved, game.Place(A, 4));

        Assert.True(game.IsFull);
        Assert.True(game.IsSolved);
        Assert.Equal(Answer, game.Cells);
    }

    [Fact]
    public void Filling_the_last_cell_wrongly_says_so_once_and_the_game_goes_on()
    {
        SudokuGame game = FilledExcept(A);

        Assert.Equal(SudokuChange.FullButWrong, game.Place(A, 1));
        Assert.True(game.IsFull);
        Assert.False(game.IsSolved);

        // Still full and still wrong: nothing more is said.
        Assert.Equal(SudokuChange.Changed, game.Place(A, 2));

        // Put right without emptying a cell first.
        Assert.Equal(SudokuChange.Solved, game.Place(A, 4));
        Assert.True(game.IsSolved);
    }

    [Fact]
    public void A_grid_that_becomes_full_and_wrong_again_says_so_again()
    {
        SudokuGame game = FilledExcept(A);
        game.Place(A, 1);

        Assert.Equal(SudokuChange.Changed, game.Erase(A));
        Assert.Equal(SudokuChange.FullButWrong, game.Place(A, 2));

        Assert.Equal(SudokuChange.Changed, game.Erase(A));
        Assert.Equal(SudokuChange.FullButWrong, game.Undo()); // the 2 is back, and the grid is full again
        Assert.Equal(2, game.Cells[A]);
    }

    [Fact]
    public void A_wrong_number_elsewhere_keeps_a_full_grid_from_being_solved()
    {
        SudokuGame game = FilledExcept(A, B);
        game.Place(B, 4); // B should be 6; this also puts A's 4 where it cannot go

        Assert.Equal(SudokuChange.FullButWrong, game.Place(A, 6));
        Assert.False(game.IsSolved);
    }

    [Fact]
    public void A_solved_puzzle_is_locked()
    {
        SudokuGame game = FilledExcept(A);
        game.Place(A, 4);

        Assert.False(game.CanUndo);
        Assert.Equal(SudokuChange.Nothing, game.Undo());
        Assert.Equal(SudokuChange.Nothing, game.Place(A, 1));
        Assert.Equal(SudokuChange.Nothing, game.Erase(A));
        Assert.Equal(SudokuChange.Nothing, game.ToggleNote(A, 1));
        Assert.Equal(Answer, game.Cells);
        Assert.True(game.IsSolved);
    }

    // --- Time ---

    [Fact]
    public void Time_adds_up()
    {
        SudokuGame game = Game();

        game.AddTime(TimeSpan.FromSeconds(1.5));
        game.AddTime(TimeSpan.FromSeconds(2.25));
        game.AddTime(TimeSpan.FromSeconds(-10));
        game.AddTime(TimeSpan.Zero);

        Assert.Equal(TimeSpan.FromSeconds(3.75), game.Elapsed);
    }

    [Fact]
    public void Time_stops_when_the_puzzle_is_solved()
    {
        SudokuGame game = FilledExcept(A);
        game.AddTime(TimeSpan.FromMinutes(5));
        game.Place(A, 4);

        game.AddTime(TimeSpan.FromMinutes(1));

        Assert.Equal(TimeSpan.FromMinutes(5), game.Elapsed);
    }

    [Fact]
    public void Time_never_passes_the_longest_time_the_screen_can_show()
    {
        SudokuGame game = Game();

        game.AddTime(TimeSpan.FromHours(99));
        game.AddTime(TimeSpan.FromHours(2));
        Assert.Equal(new TimeSpan(99, 59, 59), game.Elapsed);

        game.AddTime(TimeSpan.MaxValue);
        Assert.Equal(SudokuGame.LongestTime, game.Elapsed);
    }

    // --- What the session records about a solved puzzle ---

    [Fact]
    public void Only_a_solved_puzzle_can_be_marked_as_a_best_time_or_as_answered()
    {
        SudokuGame game = FilledExcept(A);

        game.MarkBestTime();
        game.MarkSolvedAnswered();
        Assert.False(game.BestTime);
        Assert.False(game.SolvedAnswered);

        game.Place(A, 4);
        game.MarkBestTime();
        game.MarkSolvedAnswered();
        Assert.True(game.BestTime);
        Assert.True(game.SolvedAnswered);
    }

    // --- Saving ---

    /// <summary>A game with notes, a number, undo steps and time, as the theory of damaged saves expects it.</summary>
    private static SudokuGame GameInProgress()
    {
        SudokuGame game = Game(SudokuLevel.Medium);
        game.ToggleNote(A, 1);
        game.ToggleNote(A, 2);
        game.Place(B, 6);
        game.AddTime(TimeSpan.FromSeconds(75.9));
        return game;
    }

    private static void AssertSame(SudokuGame expected, SudokuGame actual)
    {
        Assert.Equal(expected.Cells, actual.Cells);
        Assert.Equal(expected.Level, actual.Level);
        for (int cell = 0; cell < 81; cell++)
        {
            Assert.Equal(expected.Notes(cell), actual.Notes(cell));
            Assert.Equal(expected.IsGiven(cell), actual.IsGiven(cell));
        }
        Assert.Equal(expected.IsSolved, actual.IsSolved);
        Assert.Equal(expected.CanUndo, actual.CanUndo);
        Assert.Equal(expected.BestTime, actual.BestTime);
        Assert.Equal(expected.SolvedAnswered, actual.SolvedAnswered);
        Assert.Equal(Math.Floor(expected.Elapsed.TotalSeconds), actual.Elapsed.TotalSeconds);
    }

    [Fact]
    public void A_saved_game_looks_like_this()
    {
        string notes = string.Join(',', Enumerable.Range(0, 81).Select(cell => cell == A ? "3" : "0"));
        string cells = SudokuSolverTests.Puzzle[..B] + "6" + SudokuSolverTests.Puzzle[(B + 1)..];

        Assert.Equal($"1;1;75;00;{SudokuSolverTests.Puzzle};{cells};{notes};2:0:0,2:0:1,3:0:0", GameInProgress().Save());
    }

    [Fact]
    public void A_game_in_progress_comes_back_exactly_with_its_undo_history()
    {
        SudokuGame game = GameInProgress();
        string saved = game.Save();

        SudokuGame restored = SudokuGame.TryRestore(saved)!;

        Assert.NotNull(restored);
        Assert.Equal(saved, restored.Save());
        AssertSame(game, restored);
        Assert.Equal(TimeSpan.FromSeconds(75), restored.Elapsed);

        while (game.CanUndo)
        {
            Assert.Equal(game.Undo(), restored.Undo());
            AssertSame(game, restored);
        }
        Assert.False(restored.CanUndo);
        Assert.Equal(Givens, restored.Cells);
    }

    [Fact]
    public void A_new_game_and_a_solved_game_come_back_too()
    {
        SudokuGame fresh = Game(SudokuLevel.Hard);
        AssertSame(fresh, SudokuGame.TryRestore(fresh.Save())!);

        SudokuGame solved = FilledExcept(A);
        solved.AddTime(TimeSpan.FromSeconds(321));
        solved.Place(A, 4);
        solved.MarkBestTime();
        SudokuGame back = SudokuGame.TryRestore(solved.Save())!;
        AssertSame(solved, back);
        Assert.True(back.IsSolved);
        Assert.True(back.BestTime);
        Assert.False(back.SolvedAnswered);
        Assert.Equal(SudokuChange.Nothing, back.Undo());

        solved.MarkSolvedAnswered();
        Assert.True(SudokuGame.TryRestore(solved.Save())!.SolvedAnswered);
    }

    [Fact]
    public void A_full_wrong_grid_comes_back_unsolved_and_playable()
    {
        SudokuGame game = FilledExcept(A);
        game.Place(A, 1);

        SudokuGame restored = SudokuGame.TryRestore(game.Save())!;

        Assert.True(restored.IsFull);
        Assert.False(restored.IsSolved);
        Assert.Equal(SudokuChange.Solved, restored.Place(A, 4));
    }

    [Fact]
    public void Every_save_made_during_play_comes_back_exactly()
    {
        int[] open = Enumerable.Range(0, 81).Where(cell => Givens[cell] == 0).ToArray();
        for (int seed = 1; seed <= 5; seed++)
        {
            var random = new Random(seed);
            SudokuGame game = Game();
            for (int move = 0; move < 300; move++)
            {
                int cell = open[random.Next(open.Length)], digit = random.Next(1, 10);
                switch (random.Next(5))
                {
                    case 0: game.Place(cell, digit); break;
                    case 1: game.Place(cell, Answer[cell]); break;
                    case 2: game.ToggleNote(cell, digit); break;
                    case 3: game.Erase(cell); break;
                    default: game.Undo(); break;
                }
                game.AddTime(TimeSpan.FromSeconds(random.Next(40)));

                string saved = game.Save();
                SudokuGame? restored = SudokuGame.TryRestore(saved);
                Assert.NotNull(restored);
                Assert.Equal(saved, restored.Save());
                AssertSame(game, restored);
            }
        }
    }

    public static TheoryData<string, string?> DamagedSaves()
    {
        string good = GameInProgress().Save();
        string With(int part, Func<string, string> change)
        {
            string[] parts = good.Split(';');
            parts[part] = change(parts[part]);
            return string.Join(';', parts);
        }
        string At(string text, int index, char value) => text[..index] + value + text[(index + 1)..];
        string NoteAt(string notes, int cell, string value)
        {
            string[] each = notes.Split(',');
            each[cell] = value;
            return string.Join(',', each);
        }
        const int version = 0, level = 1, time = 2, flags = 3, givens = 4, cells = 5, notes = 6, undo = 7;

        return new TheoryData<string, string?>
        {
            { "nothing saved", null },
            { "empty", "" },
            { "not a save", "sudoku" },
            { "cut short", good[..150] },
            { "a part missing", string.Join(';', good.Split(';').Take(7)) },
            { "a part too many", good + ";" },
            { "another version", With(version, _ => "2") },
            { "no version", With(version, _ => "") },
            { "level 3", With(level, _ => "3") },
            { "level not a number", With(level, _ => "x") },
            { "level with a space", With(level, _ => " 1") },
            { "level with two digits", With(level, _ => "01") },
            { "negative time", With(time, _ => "-5") },
            { "time not a number", With(time, _ => "abc") },
            { "time with a fraction", With(time, _ => "1.5") },
            { "no time", With(time, _ => "") },
            { "time past the longest", With(time, _ => "360000") },
            { "time far too long", With(time, _ => "99999999999999999999") },
            { "flag that is not 0 or 1", With(flags, _ => "02") },
            { "one flag", With(flags, _ => "0") },
            { "three flags", With(flags, _ => "000") },
            { "best time on an unsolved puzzle", With(flags, _ => "10") },
            { "answered on an unsolved puzzle", With(flags, _ => "01") },
            { "80 givens", With(givens, text => text[..80]) },
            { "82 givens", With(givens, text => text + "0") },
            { "a letter among the givens", With(givens, text => At(text, A, 'x')) },
            { "givens with many solutions", With(givens, _ => new string('0', 81)) + "" },
            { "givens that break a rule", With(givens, text => At(text, A, '5')) },
            { "a given the cells do not show", With(givens, text => At(text, A, '4')) },
            { "80 cells", With(cells, text => text[..80]) },
            { "82 cells", With(cells, text => text + "0") },
            { "a letter among the cells", With(cells, text => At(text, C, 'x')) },
            { "a value past 9 among the cells", With(cells, text => At(text, C, ':')) },
            { "an entry on top of a given", With(cells, text => At(text, Given, '1')) },
            { "a given gone from the cells", With(cells, text => At(text, Given, '0')) },
            { "80 notes", With(notes, text => text[2..]) },
            { "82 notes", With(notes, text => text + ",0") },
            { "a note that is not a number", With(notes, text => NoteAt(text, C, "x")) },
            { "a note past all nine", With(notes, text => NoteAt(text, C, "512")) },
            { "a negative note", With(notes, text => NoteAt(text, C, "-1")) },
            { "an empty note", With(notes, text => NoteAt(text, C, "")) },
            { "notes on a given", With(notes, text => NoteAt(text, Given, "1")) },
            { "notes on a cell holding a number", With(notes, text => NoteAt(text, B, "1")) },
            { "an undo step for a given", With(undo, _ => "0:0:0") },
            { "an undo step past the grid", With(undo, _ => "81:0:0") },
            { "an undo step with a value past 9", With(undo, _ => "2:10:0") },
            { "an undo step with a note past all nine", With(undo, _ => "2:0:512") },
            { "an undo step with a number and notes", With(undo, _ => "2:5:3") },
            { "an undo step with a part missing", With(undo, _ => "2:0") },
            { "an undo step with a part too many", With(undo, _ => "2:0:0:0") },
            { "an undo step that is not a number", With(undo, _ => "2:x:0") },
            { "an undo list ending in a comma", With(undo, text => text + ",") },
            { "more undo steps than are kept", With(undo, _ => string.Join(',', Enumerable.Repeat("2:0:0", SudokuGame.MostUndoSteps + 1))) },
        };
    }

    [Theory]
    [MemberData(nameof(DamagedSaves))]
    public void A_damaged_or_impossible_save_is_refused(string what, string? saved)
    {
        Assert.True(SudokuGame.TryRestore(saved) is null, what);
    }

    [Fact]
    public void A_save_whose_givens_are_too_open_to_search_is_refused_without_a_long_wait()
    {
        string notes = string.Join(',', Enumerable.Repeat("0", 81));
        string saved = $"1;0;12;00;{SudokuSolverTests.TooOpen};{SudokuSolverTests.TooOpen};{notes};";

        Task<SudokuGame?> restoring = Task.Run(() => SudokuGame.TryRestore(saved));

        Assert.True(restoring.Wait(TimeSpan.FromSeconds(5)), "no answer after 5 seconds");
        Assert.Null(restoring.Result);
    }

    [Fact]
    public void The_save_the_damaged_ones_are_made_from_is_itself_good()
    {
        Assert.NotNull(SudokuGame.TryRestore(GameInProgress().Save()));
        string full = string.Join(',', Enumerable.Repeat("2:0:0", SudokuGame.MostUndoSteps));
        string[] parts = GameInProgress().Save().Split(';');
        parts[7] = full;
        Assert.NotNull(SudokuGame.TryRestore(string.Join(';', parts)));
    }
}
