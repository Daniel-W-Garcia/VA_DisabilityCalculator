namespace VACalculatorApp;

public partial class GamesPage : ContentPage
{
    // True while a game is being opened, so a double tap opens it once.
    private bool _openingGame;

    public GamesPage()
    {
        InitializeComponent();
    }

    private async void Game_OnClicked(object? sender, EventArgs e)
    {
        if (_openingGame || (sender as BindableObject)?.BindingContext is not GameInfo game) return;
        _openingGame = true;

        try
        {
            await Shell.Current.GoToAsync(game.Route);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not open the game", ex.Message, "OK");
        }
        finally
        {
            _openingGame = false;
        }
    }
}
