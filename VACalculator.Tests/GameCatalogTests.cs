using VACalculatorApp;

namespace VACalculator.Tests;

public class GameCatalogTests
{
    [Fact]
    public void Knights_Tour_is_listed_with_its_route()
    {
        GameInfo game = Assert.Single(GameCatalog.Games, g => g.Name == "Knight's Tour");

        Assert.Equal("knighttour", game.Route);
        Assert.Equal("Move the knight to every square exactly once.", game.Description);
    }

    [Fact]
    public void Power_Up_is_listed_second_with_its_route()
    {
        GameInfo game = GameCatalog.Games[1];

        Assert.Equal("Power Up", game.Name);
        Assert.Equal("powerup", game.Route);
        Assert.Equal("Slide the tiles. Equal tiles merge and double.", game.Description);
    }

    [Fact]
    public void Sudoku_is_listed_third_with_its_route()
    {
        GameInfo game = GameCatalog.Games[2];

        Assert.Equal("Sudoku", game.Name);
        Assert.Equal("sudoku", game.Route);
        Assert.Equal("Fill the grid so every row, column and box has 1 to 9.", game.Description);
    }

    [Fact]
    public void Every_game_has_a_name_a_description_and_a_route()
    {
        Assert.NotEmpty(GameCatalog.Games);
        Assert.All(GameCatalog.Games, game =>
        {
            Assert.False(string.IsNullOrWhiteSpace(game.Name));
            Assert.False(string.IsNullOrWhiteSpace(game.Description));
            Assert.False(string.IsNullOrWhiteSpace(game.Route));
        });
    }

    [Fact]
    public void No_two_games_share_a_name_or_a_route()
    {
        Assert.Equal(GameCatalog.Games.Count, GameCatalog.Games.Select(g => g.Name).Distinct().Count());
        Assert.Equal(GameCatalog.Games.Count, GameCatalog.Games.Select(g => g.Route).Distinct().Count());
    }

    [Fact]
    public void The_spoken_description_is_the_name_then_the_description()
    {
        var game = new GameInfo("Knight's Tour", "Move the knight to every square exactly once.", "knighttour");

        Assert.Equal("Knight's Tour. Move the knight to every square exactly once.", game.SpokenDescription);
    }
}
