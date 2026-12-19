using System.Text;
using System.Text.Json;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.ChartSeries;

public sealed class ChartSeriesJsonWriterTests
{
    private static string Write(params ChartSeriesLine[] series) => Encoding.UTF8.GetString(ChartSeriesJsonWriter.Write(series));

    [Fact]
    public void The_shape_is_series_with_name_slot_and_points_of_time_and_value_property_for_property()
    {
        var json = Write(new ChartSeriesLine("Reference price", 0, [new ChartSeriesPoint(new DateOnly(2026, 12, 16), 31.2m)]));

        Assert.Equal("""{"series":[{"name":"Reference price","slot":0,"points":[{"time":"2026-12-16","value":31.2}]}]}""", json);
        using var document = JsonDocument.Parse(json);
        var line = document.RootElement.GetProperty("series")[0];
        Assert.Equal(["name", "slot", "points"], line.EnumerateObject().Select(property => property.Name));
        Assert.Equal(["time", "value"], line.GetProperty("points")[0].EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public void Points_are_written_oldest_first_whatever_the_input_order()
    {
        var json = Write(new ChartSeriesLine("Line", 0,
        [
            new ChartSeriesPoint(new DateOnly(2026, 12, 17), 2m),
            new ChartSeriesPoint(new DateOnly(2026, 12, 15), 1m),
        ]));

        Assert.Contains("""[{"time":"2026-12-15","value":1},{"time":"2026-12-17","value":2}]""", json);
    }

    [Fact]
    public void Two_series_keep_their_slots_and_an_empty_series_has_an_empty_points_array()
    {
        var json = Write(new ChartSeriesLine("Case price", 0, []), new ChartSeriesLine("Expected value", 1, []));

        Assert.Equal("""{"series":[{"name":"Case price","slot":0,"points":[]},{"name":"Expected value","slot":1,"points":[]}]}""", json);
    }
}
