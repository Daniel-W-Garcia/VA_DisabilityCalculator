namespace VACalculatorApp;

public partial class GamesPage : ContentPage
{
    // True from the tap until this page is shown again, so a double tap opens the game once.
    private bool _openingGame;

    public GamesPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _openingGame = false;
    }

    private async void Game_OnTapped(object? sender, TappedEventArgs e)
    {
        if (_openingGame || e.Parameter is not GameInfo game) return;
        _openingGame = true;

        try
        {
            await Shell.Current.GoToAsync(game.Route);
        }
        catch (Exception ex)
        {
            _openingGame = false;
            await DisplayAlertAsync("Could not open the game", ex.Message, "OK");
        }
    }
}
