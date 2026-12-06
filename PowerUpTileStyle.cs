using System.Globalization;

namespace VACalculatorApp;

/// <summary>
/// How Power Up's tiles look: a background and number colour for each value in light and dark theme, taken
/// from the app's purple palette, and a number size that fits the tile. Colours are "#RRGGBB" text.
/// </summary>
public static class PowerUpTileStyle
{
    private const string DarkNumber = "#141414";
    private const string LightNumber = "#FFFFFF";

    // Backgrounds for 2, 4, 8 ... 8192. Larger values reuse the last one.
    // Light theme: pale to deep as the value rises. Primary is #512BD4, Secondary #DFD8F7, Tertiary #2B0B98.
    private static readonly string[] LightTheme =
    [
        "#F3F0FC", "#DFD8F7", "#CBBFF2", "#B5A5EC", "#9D89E6", "#7A5BDD", "#512BD4",
        "#4522B8", "#3A1AA3", "#2B0B98", "#220A78", "#190649", "#0D0326",
    ];

    // Dark theme: muted to bright as the value rises.
    private static readonly string[] DarkTheme =
    [
        "#3A3550", "#463C70", "#52438F", "#5C47AE", "#6A52CC", "#7A5BDD", "#9D89E6",
        "#AC99EA", "#C3B5F0", "#DFD8F7", "#EAE5FA", "#F6F3FD", "#FFFFFF",
    ];

    /// <summary>The background of a cell and the colour of its number. Value 0 is an empty cell.</summary>
    public static (string Background, string Text) Colors(int value, bool darkTheme)
    {
        if (value < 2)
        {
            string empty = darkTheme ? "#262626" : "#D9D9E0";
            return (empty, empty);
        }

        string[] theme = darkTheme ? DarkTheme : LightTheme;
        int step = Math.Min(int.Log2(value) - 1, theme.Length - 1);
        string background = theme[step];

        // Whichever of the two number colours stands out more against this background.
        string text = ContrastRatio(background, DarkNumber) >= ContrastRatio(background, LightNumber) ? DarkNumber : LightNumber;
        return (background, text);
    }

    /// <summary>The colour of the board behind the cells.</summary>
    public static string BoardColor(bool darkTheme) => darkTheme ? "#0F0F0F" : "#BDBDC7";

    /// <summary>A font size at which the number fits a square tile of the given side: fewer digits, larger.</summary>
    public static double NumberSize(int value, double tileSize)
    {
        int digits = value.ToString(CultureInfo.InvariantCulture).Length;
        double share = digits switch
        {
            <= 2 => 0.44,
            3 => 0.36,
            4 => 0.29,
            5 => 0.24,
            _ => 0.20,
        };
        return share * tileSize;
    }

    /// <summary>The WCAG 2 contrast ratio of two colours, from 1 (the same) to 21 (black on white).</summary>
    public static double ContrastRatio(string hexA, string hexB)
    {
        double a = RelativeLuminance(hexA);
        double b = RelativeLuminance(hexB);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double RelativeLuminance(string hex)
    {
        double Channel(int start)
        {
            double share = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }
}
