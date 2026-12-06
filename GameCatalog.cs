namespace VACalculatorApp;

/// <summary>A game on the Games screen. <paramref name="Route"/> is the Shell route of the game's page.</summary>
public sealed record GameInfo(string Name, string Description, string Route)
{
    /// <summary>What a screen reader says for the game's card.</summary>
    public string SpokenDescription => $"{Name}. {Description}";
}

/// <summary>The games the app offers, in the order the Games screen shows them. A new game is one entry here plus its page and route.</summary>
public static class GameCatalog
{
    public static IReadOnlyList<GameInfo> Games { get; } =
    [
        new("Knight's Tour", "Move the knight to every square exactly once.", "knighttour"),
        new("Power Up", "Slide the tiles. Equal tiles merge and double.", "powerup"),
        new("Sudoku", "Fill the grid so every row, column and box has 1 to 9.", "sudoku"),
    ];
}
