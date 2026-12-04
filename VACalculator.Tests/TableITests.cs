using VACalculatorApp;

namespace VACalculator.Tests;

/// <summary>
/// Checks RatingCombiner against every cell of VA's Combined Ratings Table (38 CFR 4.25, Table I).
/// TableI.csv is a copy of the regulation's table: one line per row (19 to 94), columns 10 to 90.
/// </summary>
public class TableITests
{
    private static readonly int[] Columns = { 10, 20, 30, 40, 50, 60, 70, 80, 90 };

    private static readonly SortedDictionary<int, int[]> Table = Load();

    private static SortedDictionary<int, int[]> Load()
    {
        var table = new SortedDictionary<int, int[]>();
        string path = Path.Combine(AppContext.BaseDirectory, "TableI.csv");

        foreach (string line in File.ReadLines(path))
        {
            if (line.StartsWith('#') || line.StartsWith("row") || string.IsNullOrWhiteSpace(line))
                continue;

            int[] numbers = line.Split(',').Select(int.Parse).ToArray();
            table.Add(numbers[0], numbers[1..]);
        }

        return table;
    }

    [Fact]
    public void Table_has_every_row_from_19_to_94_and_nine_columns()
    {
        Assert.Equal(Enumerable.Range(19, 76), Table.Keys);

        foreach (var (row, values) in Table)
        {
            Assert.Equal(Columns.Length, values.Length);
            Assert.All(values, value => Assert.InRange(value, row, 100));
            Assert.Equal(values.OrderBy(value => value), values);
        }
    }

    [Theory]
    [InlineData(60, 40, 76)]
    [InlineData(76, 20, 81)]
    [InlineData(50, 30, 65)]
    [InlineData(40, 20, 52)]
    [InlineData(68, 20, 74)] // from the bilateral example in 38 CFR 4.26
    public void Table_contains_the_values_the_regulation_quotes(int row, int column, int expected)
        => Assert.Equal(expected, Table[row][Array.IndexOf(Columns, column)]);

    [Fact]
    public void Every_cell_matches_RatingCombiner()
    {
        var mismatches = new List<string>();

        foreach (var (row, values) in Table)
        {
            for (int i = 0; i < Columns.Length; i++)
            {
                int formula = RatingCombiner.Combine(new[] { row, Columns[i] });
                if (formula != values[i])
                    mismatches.Add($"{row} with {Columns[i]}: table {values[i]}, formula {formula}");
            }
        }

        Assert.True(mismatches.Count == 0, string.Join("; ", mismatches));
    }
}
