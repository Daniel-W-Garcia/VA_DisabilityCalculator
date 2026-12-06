namespace VACalculatorApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("knighttour", typeof(KnightTourPage));
        Routing.RegisterRoute("games", typeof(GamesPage));
        Routing.RegisterRoute("powerup", typeof(PowerUpPage));
        Routing.RegisterRoute("sudoku", typeof(SudokuPage));
        Routing.RegisterRoute("mainpage", typeof(MainPage));
    }
}