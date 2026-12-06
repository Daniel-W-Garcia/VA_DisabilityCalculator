using Microsoft.Maui.Controls.Shapes;

namespace VACalculatorApp;

public partial class PowerUpPage : ContentPage
{
    // How far a finger travels on the board before it counts as a swipe.
    private const double SwipeDistance = 24;

    private readonly PowerUpSession _session = new(new PreferencesStore(), Random.Shared.Next);
    private readonly Border[] _cells = new Border[PowerUpGame.Size * PowerUpGame.Size];
    private readonly Label[] _numbers = new Label[PowerUpGame.Size * PowerUpGame.Size];

    // Under every cell, the colour of an empty one; over them, copies of the tiles used only while they slide.
    private readonly Border[] _wells = new Border[PowerUpGame.Size * PowerUpGame.Size];
    private readonly Border[] _flying = new Border[PowerUpGame.Size * PowerUpGame.Size];
    private readonly Label[] _flyingNumbers = new Label[PowerUpGame.Size * PowerUpGame.Size];

    private const uint SlideTime = 100;  // milliseconds a tile takes to reach its place
    private int _moveRound;              // raised whenever the board is redrawn; a slide from an earlier round stops

    // The board never gets less than this; on a short screen the controls scroll instead.
    private const double MinBoardSide = 160;

    // Board and controls go side by side only when the controls' half is at least this wide.
    private const double MinSidePanelWidth = 260;

    private double _tileSize = 60;
    private bool _swipeUsed;     // this gesture has already made its move (or was too diagonal to read)
    private bool _messageOpen;   // a win, loss, goal or confirmation message is on screen: no moves meanwhile

    // Raised when the system rebuilds the window (it does when the font size changes), which drops any message
    // that was open without answering it. An answer that arrives for an earlier round is ignored.
    private int _messageRound;

    private readonly string[] _goalNames = PowerUpGame.Goals.Select(GoalText).ToArray();

    public PowerUpPage()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        BuildCells();
        Arrange(landscape: false);
        Render();
    }

    private static string GoalText(int goal) => goal == PowerUpGame.Endless ? "Endless" : goal.ToString("N0");

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (Application.Current is { } app)
        {
            app.RequestedThemeChanged -= OnThemeChanged; // never listen twice
            app.RequestedThemeChanged += OnThemeChanged;
        }

        Render();
        await ShowWinOrLossAsync(); // a message that was never answered is shown again
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler is null) return;

        // A new window: whatever message was open went with the old one.
        _messageRound++;
        _messageOpen = false;
    }

    // Also runs when the window has been rebuilt, so a win or loss that lost its message gets it back.
    private async void OnLoaded(object? sender, EventArgs e)
    {
        Render();
        await ShowWinOrLossAsync();
    }

    protected override void OnDisappearing()
    {
        if (Application.Current is { } app) app.RequestedThemeChanged -= OnThemeChanged;
        base.OnDisappearing();
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) => Render();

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

    // Stacked: the board and the controls share what the header leaves. The board keeps at least MinBoardSide of it;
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

    // Tall page: header, board, controls from top to bottom. Wide page: board on the left, the other two on the right.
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
            Place(BoardHost, row: 0, column: 0, rowSpan: 2);
            Place(HeaderPanel, row: 0, column: 1);
            Place(ControlsPanel, row: 1, column: 1);
        }
        else
        {
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            RootGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Place(HeaderPanel, row: 0, column: 0);
            Place(BoardHost, row: 1, column: 0);
            Place(ControlsPanel, row: 2, column: 0);
        }
    }

    private static void Place(View view, int row, int column, int rowSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetRowSpan(view, rowSpan);
    }

    private void BoardHost_OnSizeChanged(object? sender, EventArgs e)
    {
        LimitControls();

        double side = Math.Min(Math.Min(BoardHost.Width, BoardHost.Height), 520);
        if (side <= 0) return;

        BoardFrame.WidthRequest = side;
        BoardFrame.HeightRequest = side;

        double inside = side - BoardFrame.Padding.HorizontalThickness - BoardGrid.ColumnSpacing * (PowerUpGame.Size - 1);
        _tileSize = Math.Max(inside / PowerUpGame.Size, 1);
        Render();
    }

    // ---- Board ----

    private void BuildCells()
    {
        // Three layers, added in this order so each draws over the one before.
        for (int index = 0; index < _cells.Length; index++)
        {
            _wells[index] = NewTile(out _);
            Place(_wells[index], index);
        }
        for (int index = 0; index < _cells.Length; index++)
        {
            _cells[index] = NewTile(out _numbers[index]);
            Place(_cells[index], index);
        }
        for (int index = 0; index < _cells.Length; index++)
        {
            _flying[index] = NewTile(out _flyingNumbers[index]);
            _flying[index].IsVisible = false;
            _flying[index].InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(_flying[index], false);
            AutomationProperties.SetIsInAccessibleTree(_flyingNumbers[index], false);
            Place(_flying[index], index);
        }

        void Place(View tile, int index) => BoardGrid.Add(tile, column: index % PowerUpGame.Size, row: index / PowerUpGame.Size);
    }

    private static Border NewTile(out Label number)
    {
        number = new Label
        {
            FontAttributes = FontAttributes.Bold,
            FontAutoScalingEnabled = false, // sized to the tile instead
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
        };
        return new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = number,
        };
    }

    private void Paint(Border tile, Label number, int value, bool dark)
    {
        var (background, text) = PowerUpTileStyle.Colors(value, dark);

        tile.BackgroundColor = value == 0 ? Colors.Transparent : Color.FromArgb(background);
        number.Text = value == 0 ? "" : value.ToString();
        number.TextColor = Color.FromArgb(text);
        number.FontSize = PowerUpTileStyle.NumberSize(Math.Max(value, 2), _tileSize);
    }

    private void Render()
    {
        PowerUpGame game = _session.Game;
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;

        EndMovement();

        ScoreLabel.Text = $"Score: {game.Score:N0}";
        BestLabel.Text = $"Best: {_session.BestScore:N0}";
        TopTileLabel.Text = $"Top tile: {game.HighestTile:N0}";
        UndoButton.IsEnabled = game.CanUndo;

        GoalButton.Text = $"Goal: {GoalText(game.Target)}";

        BoardFrame.BackgroundColor = Color.FromArgb(PowerUpTileStyle.BoardColor(dark));

        Color empty = Color.FromArgb(PowerUpTileStyle.Colors(0, dark).Background);
        for (int index = 0; index < _cells.Length; index++)
        {
            int value = game.Cells[index];
            _wells[index].BackgroundColor = empty;
            Paint(_cells[index], _numbers[index], value, dark);

            string place = $"Row {index / PowerUpGame.Size + 1}, column {index % PowerUpGame.Size + 1}";
            SemanticProperties.SetDescription(_numbers[index], value == 0 ? $"{place}, empty" : $"{place}, {value}");
        }
    }

    // ---- Movement ----

    // Puts every tile at rest in its cell, whatever was on its way.
    private void EndMovement()
    {
        _moveRound++;
        for (int index = 0; index < _cells.Length; index++)
        {
            _flying[index].CancelAnimations();
            _flying[index].IsVisible = false;
            _cells[index].CancelAnimations();
            _cells[index].Scale = 1;
            _cells[index].Opacity = 1;
        }
    }

    // The board already shows the new position. This hides it for a moment and plays how it came about:
    // each tile slides from where it was to where it went, merged tiles give a small bump, the new tile grows in.
    private async Task ShowMoveAsync(int[] before)
    {
        EndMovement();
        int round = _moveRound;

        PowerUpGame game = _session.Game;
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        double step = _tileSize + BoardGrid.ColumnSpacing;
        var slides = new List<Task>();

        for (int index = 0; index < _cells.Length; index++) _cells[index].Opacity = 0;

        int used = 0;
        foreach (TileMove move in game.LastMoves)
        {
            Border tile = _flying[used];
            Paint(tile, _flyingNumbers[used], before[move.From], dark);
            used++;

            Grid.SetRow(tile, move.From / PowerUpGame.Size);
            Grid.SetColumn(tile, move.From % PowerUpGame.Size);
            tile.TranslationX = 0;
            tile.TranslationY = 0;
            tile.IsVisible = true;

            if (move.From == move.To) continue;
            double across = (move.To % PowerUpGame.Size - move.From % PowerUpGame.Size) * step;
            double down = (move.To / PowerUpGame.Size - move.From / PowerUpGame.Size) * step;
            slides.Add(tile.TranslateToAsync(across, down, SlideTime, Easing.CubicOut));
        }

        await Task.WhenAll(slides);
        if (round != _moveRound) return; // the board was redrawn meanwhile: a newer move, an undo, a new game

        EndMovement();
        foreach (var merged in game.LastMoves.GroupBy(move => move.To).Where(group => group.Count() > 1))
        {
            _ = Settle(_cells[merged.Key], from: 1.14);
        }
        if (game.LastSpawnIndex >= 0) _ = Settle(_cells[game.LastSpawnIndex], from: 0.6);
    }

    private static async Task Settle(View cell, double from)
    {
        cell.Scale = from;
        await cell.ScaleToAsync(1, 110, Easing.CubicOut);
    }

    // ---- Moves ----

    private void Board_OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        // A gesture starting, ending or being cancelled all leave the board ready for the next one.
        if (e.StatusType != GestureStatus.Running)
        {
            _swipeUsed = false;
            return;
        }

        double across = Math.Abs(e.TotalX);
        double along = Math.Abs(e.TotalY);
        if (Math.Max(across, along) < SwipeDistance)
        {
            // Back near where the finger went down. This also recovers when the system took a gesture away
            // and the next one arrives without being announced as new.
            _swipeUsed = false;
            return;
        }
        if (_swipeUsed) return;

        // One move per swipe. A swipe too diagonal to read makes no move.
        _swipeUsed = true;
        if (Math.Max(across, along) < 2 * Math.Min(across, along)) return;

        Slide(across > along
            ? (e.TotalX > 0 ? SlideDirection.Right : SlideDirection.Left)
            : (e.TotalY > 0 ? SlideDirection.Down : SlideDirection.Up));
    }

    private void SlideUp_OnClicked(object? sender, EventArgs e) => Slide(SlideDirection.Up);
    private void SlideDown_OnClicked(object? sender, EventArgs e) => Slide(SlideDirection.Down);
    private void SlideLeft_OnClicked(object? sender, EventArgs e) => Slide(SlideDirection.Left);
    private void SlideRight_OnClicked(object? sender, EventArgs e) => Slide(SlideDirection.Right);

    private async void Slide(SlideDirection direction)
    {
        if (_messageOpen) return;

        int[] before = _session.Game.Cells.ToArray();
        if (!_session.Slide(direction)) return;

        Render();

        PowerUpGame game = _session.Game;
        int spawned = game.LastSpawnIndex;
        if (spawned >= 0)
        {
            SemanticScreenReader.Announce(
                $"Score {game.Score}. New {game.Cells[spawned]} in row {spawned / PowerUpGame.Size + 1}, column {spawned % PowerUpGame.Size + 1}.");
        }

        await ShowMoveAsync(before);
        await ShowWinOrLossAsync();
    }

    // ---- Messages ----

    // Shows one message at a time. Gives back what the player answered, or nothing if another message is open
    // or the window was rebuilt while this one was up (the message is gone and nobody answered it).
    private async Task<T?> AskAsync<T>(Func<Task<T>> show) where T : struct
    {
        if (_messageOpen) return null;

        int round = _messageRound;
        _messageOpen = true;
        try
        {
            T answer = await show();
            return round == _messageRound ? answer : null;
        }
        finally
        {
            if (round == _messageRound) _messageOpen = false;
        }
    }

    private async Task ShowWinOrLossAsync()
    {
        PowerUpGame game = _session.Game;

        // Dismissing a message (back key, tap outside) counts as its second button, which never discards the game.
        if (game.Status == PowerUpStatus.Won)
        {
            bool? newGame = await AskAsync(() => DisplayAlertAsync(
                $"You reached {game.Target:N0}!",
                $"Score: {game.Score:N0}\nHighest tile ever: {_session.BestTile:N0}",
                "New game", "Keep going"));
            if (newGame is null) return;

            // "New game" here asks first, like the New Game button; "Cancel" there keeps going.
            if (newGame.Value)
            {
                newGame = await ConfirmNewGameAsync();
                if (newGame is null) return;
            }

            if (newGame.Value)
            {
                StartNewGame();
            }
            else
            {
                _session.KeepGoing();
                Render();
            }
            game = _session.Game;
        }

        if (game.Status == PowerUpStatus.Lost)
        {
            bool canUndo = game.CanUndo;
            bool? newGame = await AskAsync(() => DisplayAlertAsync(
                "No moves left",
                $"Score: {game.Score:N0}\nHighest tile ever: {_session.BestTile:N0}",
                "New game", canUndo ? "Undo" : "Close"));
            if (newGame is null) return;

            if (newGame.Value) StartNewGame();
            else if (canUndo) TakeMoveBack();
        }
    }

    // True if the game may be replaced: nothing would be lost, or the player said yes. Nothing if no answer came.
    private async Task<bool?> ConfirmNewGameAsync() =>
        _session.NewGameNeedsConfirmation
            ? await AskAsync(() => DisplayAlertAsync("Start a new game?", "Your current game will be lost.", "New game", "Cancel"))
            : true;

    private void StartNewGame()
    {
        _session.NewGame();
        Render();
        SemanticScreenReader.Announce($"New game. Goal {GoalText(_session.Game.Target)}.");
    }

    private void TakeMoveBack()
    {
        if (!_session.Undo()) return;

        Render();
        SemanticScreenReader.Announce($"Move taken back. Score {_session.Game.Score}.");
    }

    private void Undo_OnClicked(object? sender, EventArgs e)
    {
        if (!_messageOpen) TakeMoveBack();
    }

    private async void NewGame_OnClicked(object? sender, EventArgs e)
    {
        if (_messageOpen) return;
        if (await ConfirmNewGameAsync() == true) StartNewGame();
    }

    // Every choice counts, including the goal already shown: after "Keep going" that is how the raised goal
    // becomes the one new games start with.
    private async void Goal_OnClicked(object? sender, EventArgs e)
    {
        int? picked = await AskAsync(async () =>
            Array.IndexOf(_goalNames, await DisplayActionSheetAsync("Choose a goal", "Cancel", null, _goalNames)));
        if (picked is not >= 0) return;

        _session.ChooseGoal(PowerUpGame.Goals[picked.Value]);
        Render();
        SemanticScreenReader.Announce($"Goal {_goalNames[picked.Value]}.");
        await ShowWinOrLossAsync(); // the board may already meet the new goal
    }

    /// <summary>Keeps the game in the app's own preferences on the phone. Needs no permission.</summary>
    private sealed class PreferencesStore : IPowerUpStore
    {
        public string? Get(string key) => Preferences.Default.Get<string?>(key, null);
        public void Set(string key, string value) => Preferences.Default.Set(key, value);
    }
}
