using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

public sealed class ChartDataTableBuilderTests
{
    [Fact]
    public void The_table_holds_the_last_ninety_days_in_date_order()
    {
        var points = ChartSeriesFactory.Generated(120, index => index);

        var rows = ChartDataTableBuilder.Build([new NamedSeries("Skinport", 1, points)]);

        Assert.Equal(ChartDataTableBuilder.MaximumRows, rows.Count);
        Assert.Equal(points[30].Date, rows[0].Date);
        Assert.Equal(points[^1].Date, rows[^1].Date);
        Assert.Equal(30m, Assert.Single(rows[0].Cells).Close);
        Assert.Equal(119m, Assert.Single(rows[^1].Cells).Close);
    }

    [Fact]
    public void Carried_forward_days_are_flagged()
    {
        var first = ChartSeriesFactory.FirstDate;
        var points = new[] { new ChartPoint(first, 10m), new ChartPoint(first.AddDays(2), 12m) };

        var rows = ChartDataTableBuilder.Build([new NamedSeries("Skinport", 1, points)]);

        Assert.Equal(
            new[]
            {
                new ChartDataTableCell(10m, false),
                new ChartDataTableCell(10m, true),
                new ChartDataTableCell(12m, false),
            },
            rows.Select(row => Assert.Single(row.Cells)));
    }

    [Fact]
    public void Every_series_has_a_column_and_dates_without_its_data_are_empty()
    {
        var first = ChartSeriesFactory.FirstDate;
        var skinport = ChartSeriesFactory.Daily("10", "11", "12");
        var whiteMarket = ChartSeriesFactory.Daily(first.AddDays(1), "20", "21", "22");

        var rows = ChartDataTableBuilder.Build(
            [new NamedSeries("Skinport", 2, skinport), new NamedSeries("White.market", 5, whiteMarket)]);

        Assert.Equal(new[] { first, first.AddDays(1), first.AddDays(2), first.AddDays(3) }, rows.Select(row => row.Date));
        Assert.Equal(new ChartDataTableCell(10m, false), rows[0].Cells[0]);
        Assert.Equal(new ChartDataTableCell(null, false), rows[0].Cells[1]);
        Assert.Equal(new ChartDataTableCell(null, false), rows[3].Cells[0]);
        Assert.Equal(new ChartDataTableCell(22m, false), rows[3].Cells[1]);
    }

    [Fact]
    public void No_series_gives_no_rows()
    {
        Assert.Empty(ChartDataTableBuilder.Build([]));
    }

    [Fact]
    public void A_seventh_series_is_refused()
    {
        var series = Enumerable.Range(1, 7)
            .Select(slot => new NamedSeries("Marketplace", slot, ChartSeriesFactory.Daily("1", "2")))
            .ToArray();

        Assert.Throws<ArgumentException>(() => ChartDataTableBuilder.Build(series));
    }
}
