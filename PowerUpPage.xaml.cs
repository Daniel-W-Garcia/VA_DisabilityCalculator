using Microsoft.Maui.Controls.Shapes;

namespace VACalculatorApp;

public partial class PowerUpPage : ContentPage
{
    // How far a finger travels on the board before it counts as a swipe.
    private const double SwipeDistance = 24;

    private readonly PowerUpSession _session = new(new PreferencesStore(), Random.Shared.Next);
    private readonly Border[] _cells = new Border[PowerUpGame.Size * PowerUpGame.Size];
    private readonly Label[] _numbers = new Label[PowerUpGame.Size * PowerUpGame.Size];

    // The board never gets less than this; on a short screen the controls scroll instead.
    private const double MinBoardSide = 160;

    // Board and controls go side by side only when the controls' half is at least this wide.
    private const double MinSidePanelWidth = 260;

    private double _tileSize = 60;
    private bool _swipeUsed;     // this gesture has already made its move (or was too diagonal to read)
    private bool _messageOpen;   // a win, loss or confirmation message is on screen: no moves meanwhile
    private bool _rendering;     // the goal picker is being set by the page, not by the player

    public PowerUpPage()
    {
        InitializeComponent();

        GoalPicker.ItemsSource = PowerUpGame.Goals.Select(GoalText).ToList();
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
        for (int index = 0; index < _cells.Length; index++)
        {
            var number = new Label
            {
                FontAttributes = FontAttributes.Bold,
                FontAutoScalingEnabled = false, // sized to the tile instead
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.NoWrap,
            };
            var cell = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Content = number,
            };

            _numbers[index] = number;
            _cells[index] = cell;
            BoardGrid.Add(cell, column: index % PowerUpGame.Size, row: index / PowerUpGame.Size);
        }
    }

    private void Render()
    {
        PowerUpGame game = _session.Game;
        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;

        ScoreLabel.Text = $"Score: {game.Score:N0}";
        BestLabel.Text = $"Best: {_session.BestScore:N0}";
        TopTileLabel.Text = $"Top tile: {game.HighestTile:N0}";
        UndoButton.IsEnabled = game.CanUndo;

        _rendering = true;
        GoalPicker.SelectedIndex = PowerUpGame.Goals.ToList().IndexOf(game.Target);
        _rendering = false;

        BoardFrame.BackgroundColor = Color.FromArgb(PowerUpTileStyle.BoardColor(dark));

        for (int index = 0; index < _cells.Length; index++)
        {
            int value = game.Cells[index];
            var (background, text) = PowerUpTileStyle.Colors(value, dark);

            _cells[index].BackgroundColor = Color.FromArgb(background);
            _numbers[index].Text = value == 0 ? "" : value.ToString();
            _numbers[index].TextColor = Color.FromArgb(text);
            _numbers[index].FontSize = PowerUpTileStyle.NumberSize(Math.Max(value, 2), _tileSize);

            string place = $"Row {index / PowerUpGame.Size + 1}, column {index % PowerUpGame.Size + 1}";
            SemanticProperties.SetDescription(_numbers[index], value == 0 ? $"{place}, empty" : $"{place}, {value}");
        }
    }

    // ---- Moves ----

    private void Board_OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started)
        {
            _swipeUsed = false;
            return;
        }
        if (e.StatusType != GestureStatus.Running || _swipeUsed) return;

        double across = Math.Abs(e.TotalX);
        double along = Math.Abs(e.TotalY);
        if (Math.Max(across, along) < SwipeDistance) return;

        // One move per gesture. A swipe too diagonal to read makes no move.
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
        if (_messageOpen || !_session.Slide(direction)) return;

        Render();

        PowerUpGame game = _session.Game;
        int spawned = game.LastSpawnIndex;
        if (spawned >= 0)
        {
            _ = PopIn(_cells[spawned]);
            SemanticScreenReader.Announce(
                $"Score {game.Score}. New {game.Cells[spawned]} in row {spawned / PowerUpGame.Size + 1}, column {spawned % PowerUpGame.Size + 1}.");
        }

        await ShowWinOrLossAsync();
    }

    private static async Task PopIn(View cell)
    {
        cell.Scale = 0.6;
        await cell.ScaleToAsync(1, 90, Easing.CubicOut);
    }

    // ---- Messages ----

    private async Task ShowWinOrLossAsync()
    {
        if (_messageOpen) return;
        _messageOpen = true;
        try
        {
            PowerUpGame game = _session.Game;

            // Dismissing the message (back key, tap outside) counts as the second button, which never discards the game.
            if (game.Status == PowerUpStatus.Won)
            {
                bool newGame = await DisplayAlertAsync(
                    $"You reached {game.Target:N0}!",
                    $"Score: {game.Score:N0}\nHighest tile ever: {_session.BestTile:N0}",
                    "New game", "Keep going");
                // The win message's "New game" asks first, like the New Game button; "Cancel" there keeps going.
                if (newGame && await ConfirmNewGameAsync()) _session.NewGame();
                else _session.KeepGoing();
                Render();
                game = _session.Game;
            }

            if (game.Status == PowerUpStatus.Lost)
            {
                bool canUndo = game.CanUndo;
                bool newGame = await DisplayAlertAsync(
                    "No moves left",
                    $"Score: {game.Score:N0}\nHighest tile ever: {_session.BestTile:N0}",
                    "New game", canUndo ? "Undo" : "Close");
                if (newGame) _session.NewGame();
                else if (canUndo) _session.Undo();
                Render();
            }
        }
        finally
        {
            _messageOpen = false;
        }
    }

    private void Undo_OnClicked(object? sender, EventArgs e)
    {
        if (_messageOpen) return;
        if (_session.Undo()) Render();
    }

    private async void NewGame_OnClicked(object? sender, EventArgs e)
    {
        if (_messageOpen) return;

        _messageOpen = true;
        try
        {
            if (!await ConfirmNewGameAsync()) return;
        }
        finally
        {
            _messageOpen = false;
        }

        _session.NewGame();
        Render();
    }

    // True if the game may be replaced: nothing would be lost, or the player said yes.
    private async Task<bool> ConfirmNewGameAsync() =>
        !_session.NewGameNeedsConfirmation
        || await DisplayAlertAsync("Start a new game?", "Your current game will be lost.", "New game", "Cancel");

    private async void GoalPicker_OnSelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_rendering || _messageOpen || GoalPicker.SelectedIndex < 0) return;

        _session.ChooseGoal(PowerUpGame.Goals[GoalPicker.SelectedIndex]);
        Render();
        await ShowWinOrLossAsync(); // the board may already meet the new goal
    }

    /// <summary>Keeps the game in the app's own preferences on the phone. Needs no permission.</summary>
    private sealed class PreferencesStore : IPowerUpStore
    {
        public string? Get(string key) => Preferences.Default.Get<string?>(key, null);
        public void Set(string key, string value) => Preferences.Default.Set(key, value);
    }
}
