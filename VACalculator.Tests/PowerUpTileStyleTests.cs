using VACalculatorApp;

namespace VACalculator.Tests;

public class PowerUpTileStyleTests
{
    private static IEnumerable<int> EveryTileValue()
    {
        for (int value = 2; value <= PowerUpGame.LargestTile; value *= 2) yield return value;
    }

    public static TheoryData<int, bool> EveryTileInBothThemes()
    {
        var data = new TheoryData<int, bool>();
        foreach (int value in EveryTileValue())
        {
            data.Add(value, false);
            data.Add(value, true);
        }
        return data;
    }

    [Fact]
    public void Contrast_is_measured_the_standard_way()
    {
        Assert.Equal(21.0, PowerUpTileStyle.ContrastRatio("#000000", "#FFFFFF"), 2);
        Assert.Equal(21.0, PowerUpTileStyle.ContrastRatio("#FFFFFF", "#000000"), 2);
        Assert.Equal(1.0, PowerUpTileStyle.ContrastRatio("#512BD4", "#512bd4"), 2);
        Assert.Equal(4.54, PowerUpTileStyle.ContrastRatio("#767676", "#FFFFFF"), 2); // the well-known "just passes" grey
    }

    [Theory]
    [MemberData(nameof(EveryTileInBothThemes))]
    public void Every_tile_number_has_contrast_of_at_least_4_5(int value, bool darkTheme)
    {
        var (background, text) = PowerUpTileStyle.Colors(value, darkTheme);

        double contrast = PowerUpTileStyle.ContrastRatio(background, text);

        Assert.True(contrast >= 4.5, $"{value} ({(darkTheme ? "dark" : "light")}): {text} on {background} is {contrast:0.00}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tiles_up_to_8192_and_the_empty_cell_all_have_different_backgrounds(bool darkTheme)
    {
        var backgrounds = EveryTileValue().Where(value => value <= 8192).Prepend(0)
            .Select(value => PowerUpTileStyle.Colors(value, darkTheme).Background.ToUpperInvariant())
            .ToList();

        Assert.Equal(backgrounds.Count, backgrounds.Distinct().Count());
        Assert.DoesNotContain(PowerUpTileStyle.BoardColor(darkTheme).ToUpperInvariant(), backgrounds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Values_past_the_last_step_reuse_its_colours(bool darkTheme)
    {
        Assert.Equal(PowerUpTileStyle.Colors(8192, darkTheme), PowerUpTileStyle.Colors(16384, darkTheme));
        Assert.Equal(PowerUpTileStyle.Colors(8192, darkTheme), PowerUpTileStyle.Colors(131072, darkTheme));
    }

    [Fact]
    public void Numbers_fit_their_tile()
    {
        const double tile = 70;
        foreach (int value in EveryTileValue())
        {
            int digits = value.ToString().Length;
            double size = PowerUpTileStyle.NumberSize(value, tile);

            // A bold digit is about 0.62 of the font size wide; leave a margin inside the tile.
            Assert.True(digits * 0.62 * size <= 0.86 * tile, $"{value} at size {size:0.0} is too wide for a {tile} tile");
            Assert.True(size <= 0.5 * tile, $"{value} at size {size:0.0} is too tall for a {tile} tile");
            Assert.True(size >= 0.18 * tile, $"{value} at size {size:0.0} is too small to read");
        }
    }

    [Fact]
    public void Numbers_with_more_digits_are_smaller_and_size_follows_the_tile()
    {
        Assert.True(PowerUpTileStyle.NumberSize(8, 70) > PowerUpTileStyle.NumberSize(128, 70));
        Assert.True(PowerUpTileStyle.NumberSize(128, 70) > PowerUpTileStyle.NumberSize(1024, 70));
        Assert.True(PowerUpTileStyle.NumberSize(1024, 70) > PowerUpTileStyle.NumberSize(16384, 70));
        Assert.True(PowerUpTileStyle.NumberSize(16384, 70) > PowerUpTileStyle.NumberSize(131072, 70));
        Assert.Equal(2 * PowerUpTileStyle.NumberSize(64, 40), PowerUpTileStyle.NumberSize(64, 80), 6);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(4, false)]
    [InlineData(2, true)]
    [InlineData(4, true)]
    public void The_smallest_tiles_stand_out_from_an_empty_cell(int value, bool darkTheme)
    {
        string tile = PowerUpTileStyle.Colors(value, darkTheme).Background;
        string empty = PowerUpTileStyle.Colors(0, darkTheme).Background;

        double contrast = PowerUpTileStyle.ContrastRatio(tile, empty);

        Assert.True(contrast >= 1.6, $"{value} ({(darkTheme ? "dark" : "light")}): {tile} beside {empty} is {contrast:0.00}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_empty_cell_can_be_told_from_the_board_behind_it(bool darkTheme)
    {
        double contrast = PowerUpTileStyle.ContrastRatio(PowerUpTileStyle.Colors(0, darkTheme).Background, PowerUpTileStyle.BoardColor(darkTheme));

        Assert.True(contrast >= 1.15, $"{(darkTheme ? "dark" : "light")}: {contrast:0.00}");
    }
}
