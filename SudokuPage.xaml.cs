using System.Diagnostics;

namespace VACalculatorApp;

/// <summary>
/// The Sudoku screen. It never shows whether a number is right: nothing but the selected cell changes colour, and
/// the only verdict is the message when the grid is full.
/// </summary>
public partial class SudokuPage : ContentPage
{
    private const int Side = SudokuSolver.Side;

    // The grid never gets less than this; on a short screen the controls scroll instead.
    private const double MinBoardSide = 200;
    private const double MaxBoardSide = 560;

    // Grid and controls go side by side only when the controls' half is at least this wide.
    private const double MinSidePanelWidth = 260;

    // Notes are drawn in the system's fixed-width font so that each keeps its place in the three by three.
    private const string NumberFont = "OpenSansRegular";
    private const string NoteFont = "monospace";

    private readonly SudokuSession _session = new(new PreferencesGameStore());
    private readonly MessageGate _gate = new();
    private readonly Grid[] _boxes = new Grid[Side];
    private readonly Button[] _cells = new Button[SudokuSolver.CellCount];
    private readonly Button[] _digits = new Button[Side];

    // Time on the puzzle is counted from this watch and handed to the game every second and before every change.
    private readonly Stopwatch _watch = new();
    private IDispatcherTimer? _clock;
    private Window? _window;

    private double _cellSize = 36;
    private int _selected = -1;       // the cell the number buttons act on, or -1
    private bool _notesOn;            // the number buttons add and remove notes instead of placing numbers
    private bool _making;             // a puzzle is being made: nothing can be changed meanwhile
    private bool _showing;            // this page is on screen
    private bool _windowActive = true;
    private bool _threeAcross = true; // how the Notes, Undo and New Game buttons are laid out

    public SudokuPage()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        BuildGrid();
        BuildPad();
        Arrange(landscape: false);
        ArrangeActions(threeAcross: true, force: true);
        TimerSwitch.IsToggled = _session.ShowTimer;
        Render();
    }

    // ---- Coming and going ----

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Application.Current is { } app)
        {
            app.RequestedThemeChanged -= OnThemeChanged; // never listen twice
            app.RequestedThemeChanged += OnThemeChanged;
        }
        // A page that has just been opened may not have been given its window yet; the app has only the one.
        WatchWindow(Window ?? Application.Current?.Windows.FirstOrDefault());

        _showing = true;
        Render();
        UpdateClock();

        if (_session.Game is null) await MakePuzzleAsync(_session.Level); // the first visit, or a save that could not be read
        else if (Handler is not null) await ShowSolvedAsync();            // a message that was never answered is shown again

        // A page opened for the first time has no window yet. A message asked for now would be held back and shown
        // on top of the one OnLoaded shows, with its answer ignored; OnLoaded alone shows it.
    }

    protected override void OnDisappearing()
    {
        if (Application.Current is { } app) app.RequestedThemeChanged -= OnThemeChanged;
        WatchWindow(null);

        _showing = false;
        UpdateClock(); // stops the time and saves
        base.OnDisappearing();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler is not null) _gate.Reset(); // a new window: whatever message was open went with the old one
    }

    // Also runs when the window has been rebuilt, so a solved puzzle that lost its message gets it back.
    private async void OnLoaded(object? sender, EventArgs e)
    {
        Render();
        await ShowSolvedAsync();
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Render();

    // The time stops while the app is in the background.
    private void WatchWindow(Window? window)
    {
        if (_window is not null)
        {
            _window.Activated -= OnWindowActivated;
            _window.Deactivated -= OnWindowDeactivated;
        }
        _window = window;
        if (_window is not null)
        {
            _window.Activated += OnWindowActivated;
            _window.Deactivated += OnWindowDeactivated;
        }
    }

    private void OnWindowActivated(object? sender, EventArgs e)
    {
        _windowActive = true;
        UpdateClock();
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        _windowActive = false;
        UpdateClock();
    }

    // ---- Time ----

    // The time runs only while this screen is showing an unsolved puzzle.
    private void UpdateClock()
    {
        bool run = _showing && _windowActive && !_making && _session.Game is { IsSolved: false };
        if (run == _watch.IsRunning) return;

        if (run)
        {
            _watch.Restart();
            if (_clock is null)
            {
                _clock = Dispatcher.CreateTimer();
                _clock.Interval = TimeSpan.FromSeconds(1);
                _clock.Tick += (_, _) =>
                {
                    CountTime();
                    RenderTime();
                };
            }
            _clock.Start();
        }
        else
        {
            CountTime();
            _watch.Reset();
            _clock?.Stop();
            _session.Save();
        }
    }

    private void CountTime()
    {
        if (!_watch.IsRunning) return;

        _session.AddTime(_watch.Elapsed);
        _watch.Restart();
    }

    private void Timer_OnToggled(object? sender, ToggledEventArgs e)
    {
        if (e.Value == _session.ShowTimer) return;

        _session.SetShowTimer(e.Value);
        RenderTime();
    }

    // ---- Layout ----

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0 || height <= 0) return;

        double sidePanel = (width - RootGrid.Padding.HorizontalThickness - RootGrid.ColumnSpacing) / 2;
        Arrange(landscape: width > height && sidePanel >= MinSidePanelWidth);
        LimitControls();
    }

    private void Panel_OnSizeChanged(object? sender, EventArgs e) => LimitControls();

    // Stacked: the grid and the controls share what the header leaves. The grid keeps at least MinBoardSide of it;
    // the controls take the rest and scroll if that is not enough. Worked out from their sizes as laid out.
    private void LimitControls()
    {
        bool sideBySide = RootGrid.ColumnDefinitions.Count == 2;
        if (sideBySide)
        {
            ControlsPanel.MaximumHeightRequest = double.PositiveInfinity;
            return;
        }
        if (BoardHost.Height < 0 || ControlsPanel.Height <= 0) return;

        double shared = BoardHost.Height + ControlsPanel.Height;
        double limit = Math.Max(Math.Floor(shared - MinBoardSide), 48);
        if (Math.Abs(limit - ControlsPanel.MaximumHeightRequest) > 1) ControlsPanel.MaximumHeightRequest = limit;
    }

    // Tall page: header, grid, controls from top to bottom. Wide page: grid on the left, the other two on the right.
    private void Arrange(bool landscape)
    {
        if (landscape == (RootGrid.ColumnDefinitions.Count == 2) && RootGrid.RowDefinitions.Count > 0) return;

        RootGrid.RowDefinitions.Clear();
        RootGrid.ColumnDefinitions.Clear();

        if (landscape)
        {
            RootGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            RootGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            PutAt(BoardHost, row: 0, column: 0, rowSpan: 2);
            PutAt(HeaderPanel, row: 0, column: 1);
            PutAt(ControlsPanel, row: 1, column: 1);
        }
        else
        {
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            PutAt(HeaderPanel, row: 0, column: 0);
            PutAt(BoardHost, row: 1, column: 0);
            PutAt(ControlsPanel, row: 2, column: 0);
        }
    }

    private static void PutAt(View view, int row, int column, int rowSpan = 1, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetRowSpan(view, rowSpan);
        Grid.SetColumnSpan(view, columnSpan);
    }

    private void BoardHost_OnSizeChanged(object? sender, EventArgs e)
    {
        LimitControls();

        double side = Math.Min(Math.Min(BoardHost.Width, BoardHost.Height), MaxBoardSide);
        if (side <= 0) return;

        BoardFrame.WidthRequest = side;
        BoardFrame.HeightRequest = side;

        // What is left for nine cells after the frame, the two thick lines and the six thin ones.
        double lines = BoardFrame.Padding.HorizontalThickness + 2 * BoardGrid.ColumnSpacing + 6 * _boxes[0].ColumnSpacing;
        _cellSize = Math.Max((side - lines) / Side, 1);
        Render();
    }

    private void Actions_OnSizeChanged(object? sender, EventArgs e)
    {
        if (ActionsGrid.Width <= 0) return;

        // A button's text may wrap between words, so what has to fit in a third of the row is each button's longest
        // word. Its width is judged from the whole text's width by its share of the letters, with a margin.
        double column = (ActionsGrid.Width - 2 * ActionsGrid.ColumnSpacing) / 3;
        bool fits = new[] { NotesButton, UndoButton, NewGameButton }.All(button =>
        {
            string text = button.Text ?? "";
            if (text.Length == 0) return true;

            double padding = button.Padding.HorizontalThickness;
            double textWidth = button.Measure(double.PositiveInfinity, double.PositiveInfinity).Width - padding;
            double longestWord = textWidth * text.Split(' ').Max(word => word.Length) / text.Length;
            return longestWord * 1.15 + padding <= column;
        });
        ArrangeActions(fits, force: false);
    }

    private void ArrangeActions(bool threeAcross, bool force)
    {
        if (threeAcross == _threeAcross && !force) return;
        _threeAcross = threeAcross;

        ActionsGrid.RowDefinitions.Clear();
        ActionsGrid.ColumnDefinitions.Clear();
        for (int column = 0; column < (threeAcross ? 3 : 2); column++) ActionsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int row = 0; row < (threeAcross ? 1 : 2); row++) ActionsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        PutAt(NotesButton, row: 0, column: 0);
        PutAt(UndoButton, row: 0, column: 1);
        if (threeAcross) PutAt(NewGameButton, row: 0, column: 2);
        else PutAt(NewGameButton, row: 1, column: 0, columnSpan: 2);
    }

    // ---- Building ----

    private void BuildGrid()
    {
        for (int box = 0; box < Side; box++)
        {
            var grid = new Grid { RowSpacing = 1, ColumnSpacing = 1 };
            for (int line = 0; line < 3; line++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            }
            BoardGrid.Add(grid, box % 3, box / 3);
            _boxes[box] = grid;
        }

        for (int cell = 0; cell < _cells.Length; cell++)
        {
            int row = cell / Side, column = cell % Side, index = cell;

            // A real button, so a screen reader can press it. Its number does not grow with the system font: it is
            // sized to the cell. Never disabled, because a disabled button would change colour.
            var button = new Button
            {
                Padding = 0,
                CornerRadius = 0,
                BorderWidth = 0,
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
                FontAutoScalingEnabled = false,
                LineBreakMode = LineBreakMode.WordWrap, // notes are three short lines
            };
            button.Clicked += (_, _) => Select(index);
            _boxes[row / 3 * 3 + column / 3].Add(button, column % 3, row % 3);
            _cells[cell] = button;
        }
    }

    private void BuildPad()
    {
        for (int digit = 1; digit <= Side; digit++)
        {
            int number = digit;
            var button = new Button
            {
                Text = digit.ToString(),
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                Padding = 0,
                MinimumWidthRequest = 0,
                MinimumHeightRequest = 48,
            };
            button.Clicked += async (_, _) => await EnterAsync(number);
            PadGrid.Add(button, (digit - 1) % 5, (digit - 1) / 5);
            _digits[digit - 1] = button;
        }
    }

    // ---- Drawing ----

    private void Render()
    {
        SudokuGame? game = _making ? null : _session.Game;
        var colors = SudokuStyle.Colors(Application.Current?.RequestedTheme == AppTheme.Dark);

        MakingLabel.IsVisible = game is null;
        BoardFrame.IsVisible = game is not null;
        LevelLabel.Text = game is null ? "" : SudokuText.LevelName(game.Level);

        BoardFrame.BackgroundColor = Color.FromArgb(colors.ThickLine);
        Color thinLine = Color.FromArgb(colors.ThinLine);
        foreach (Grid box in _boxes) box.BackgroundColor = thinLine;

        if (game is not null)
        {
            Color plain = Color.FromArgb(colors.Cell), selected = Color.FromArgb(colors.SelectedCell);
            Color given = Color.FromArgb(colors.Given), entry = Color.FromArgb(colors.Entry), note = Color.FromArgb(colors.Note);
            double digitSize = SudokuStyle.DigitSize(_cellSize), noteSize = SudokuStyle.NoteSize(_cellSize);

            for (int cell = 0; cell < _cells.Length; cell++)
            {
                Button button = _cells[cell];
                int value = game.Cells[cell];

                // The selected cell is the only one ever drawn differently.
                button.BackgroundColor = cell == _selected ? selected : plain;
                if (value != 0)
                {
                    button.Text = value.ToString();
                    button.FontFamily = NumberFont;
                    button.FontSize = digitSize;
                    button.FontAttributes = game.IsGiven(cell) ? FontAttributes.Bold : FontAttributes.None;
                    button.TextColor = game.IsGiven(cell) ? given : entry;
                }
                else
                {
                    button.Text = SudokuText.NotesGrid(game.Notes(cell));
                    button.FontFamily = NoteFont;
                    button.FontSize = noteSize;
                    button.FontAttributes = FontAttributes.None;
                    button.TextColor = note;
                }
                SemanticProperties.SetDescription(button, SudokuText.Cell(game, cell) + (cell == _selected ? ", selected" : ""));
            }
        }

        NotesButton.Text = _notesOn ? "Notes: On" : "Notes: Off";
        for (int digit = 1; digit <= Side; digit++)
        {
            SemanticProperties.SetDescription(_digits[digit - 1], _notesOn ? $"Note {digit}" : $"Place {digit}");
        }
        RenderTime();
    }

    // No time appears anywhere while the timer is hidden.
    private void RenderTime()
    {
        SudokuGame? game = _making ? null : _session.Game;
        bool show = _session.ShowTimer && game is not null;

        TimeLabel.IsVisible = show;
        if (!show) return;

        string best = _session.BestTime(game!.Level) is { } time ? $"Best {SudokuText.Time(time)}" : "No best time yet";
        TimeLabel.Text = $"Time {SudokuText.Time(game.Elapsed)}  ·  {best}";
    }

    // ---- Playing ----

    private bool CanPlay => !_making && !_gate.IsOpen && _session.Game is { IsSolved: false };

    private void Select(int cell)
    {
        if (!CanPlay) return;

        _selected = cell;
        Render();
        SemanticScreenReader.Announce($"Selected. {SudokuText.Cell(_session.Game!, cell)}");
    }

    private async Task EnterAsync(int digit)
    {
        if (!CanPlay || !HasSelection()) return;

        CountTime();
        await AfterAsync(_notesOn ? _session.ToggleNote(_selected, digit) : _session.Place(_selected, digit));
    }

    private async void Erase_OnClicked(object? sender, EventArgs e)
    {
        if (!CanPlay || !HasSelection()) return;

        CountTime();
        await AfterAsync(_session.Erase(_selected));
    }

    private async void Undo_OnClicked(object? sender, EventArgs e)
    {
        if (!CanPlay) return;

        CountTime();
        SudokuChange change = _session.Undo();
        if (change == SudokuChange.Nothing)
        {
            SemanticScreenReader.Announce("Nothing to undo.");
            return;
        }
        _selected = _session.Game!.LastChangedCell; // show where the change was taken back
        await AfterAsync(change);
    }

    private void Notes_OnClicked(object? sender, EventArgs e)
    {
        if (_gate.IsOpen) return;

        _notesOn = !_notesOn;
        Render();
        SemanticScreenReader.Announce(_notesOn ? "Notes on." : "Notes off.");
    }

    private bool HasSelection()
    {
        if (_selected >= 0) return true;

        SemanticScreenReader.Announce("Select a cell first.");
        return false;
    }

    // Redraws, says what the cell holds now, and gives the verdict if the grid has just become full.
    private async Task AfterAsync(SudokuChange change)
    {
        SudokuGame game = _session.Game!;
        if (change == SudokuChange.Nothing)
        {
            if (game.IsGiven(_selected)) SemanticScreenReader.Announce("A given number cannot be changed.");
            return;
        }

        if (change == SudokuChange.Solved) _selected = -1;
        Render();
        SemanticScreenReader.Announce(SudokuText.Cell(game, game.LastChangedCell));

        if (change == SudokuChange.Solved)
        {
            UpdateClock();
            await ShowSolvedAsync();
        }
        else if (change == SudokuChange.FullButWrong)
        {
            // Only that it is not solved; never where.
            await _gate.AskAsync(async () =>
            {
                await DisplayAlertAsync("Not solved yet", "Something is out of place.", "OK");
                return true;
            });
        }
    }

    // ---- Messages ----

    private async Task ShowSolvedAsync()
    {
        if (_making || _session.Game is not { IsSolved: true, SolvedAnswered: false } game) return;

        string message = $"{SudokuText.LevelName(game.Level)} puzzle.";
        if (_session.ShowTimer)
        {
            message += $" Time {SudokuText.Time(game.Elapsed)}.";
            if (game.BestTime) message += " A new best time!";
            else if (_session.BestTime(game.Level) is { } best) message += $" Best {SudokuText.Time(best)}.";
        }

        bool? newGame = await _gate.AskAsync(() => DisplayAlertAsync("Solved!", message, "New game", "Close"));
        if (newGame is null) return; // another message is up, or the window was rebuilt: it is shown again later

        _session.AnswerSolved();
        if (newGame.Value) await NewGameAsync(confirm: false);
    }

    private async void NewGame_OnClicked(object? sender, EventArgs e) => await NewGameAsync(confirm: true);

    private async Task NewGameAsync(bool confirm)
    {
        if (_making || _gate.IsOpen) return;

        if (confirm && _session.Game is { IsSolved: false, HasPlayerMarks: true })
        {
            bool? sure = await _gate.AskAsync(() =>
                DisplayAlertAsync("Start a new puzzle?", "Your current puzzle will be lost.", "New puzzle", "Cancel"));
            if (sure != true) return;
        }

        // The level chosen last time comes first.
        SudokuLevel[] levels = [_session.Level, .. Enum.GetValues<SudokuLevel>().Where(level => level != _session.Level)];
        string[] names = levels.Select(SudokuText.LevelName).ToArray();
        int? picked = await _gate.AskAsync(async () =>
            Array.IndexOf(names, await DisplayActionSheetAsync("Choose a level", "Cancel", null, names)));
        if (picked is not >= 0) return;

        await MakePuzzleAsync(levels[picked.Value]);
    }

    // Made away from the screen's own thread, so the screen never looks stuck. A puzzle that arrives after the page
    // was left is still started and saved.
    private async Task MakePuzzleAsync(SudokuLevel level)
    {
        if (_making) return;

        _making = true;
        _selected = -1;
        _notesOn = false;
        UpdateClock(); // the time of the puzzle being replaced stops here
        Render();
        try
        {
            SudokuPuzzle puzzle = await Task.Run(() => SudokuMaker.Make(level, Random.Shared.Next));
            _session.Start(puzzle);
        }
        finally
        {
            _making = false;
        }

        Render();
        UpdateClock();
        SemanticScreenReader.Announce($"New {SudokuText.LevelName(level)} puzzle.");
    }
}
