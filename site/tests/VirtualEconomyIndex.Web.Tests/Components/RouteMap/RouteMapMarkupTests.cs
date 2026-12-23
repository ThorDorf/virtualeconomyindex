using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.RouteMap;

public sealed class RouteMapMarkupTests
{
    [Fact]
    public async Task The_trip_is_lit_and_written_out_without_a_script()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "route-map");

        var trip = document.Case("route-map--trip");
        Assert.Equal(["Jita", "Dodixie"], trip.QuerySelectorAll("[data-lit='true']").Select(hub => hub.GetAttribute("data-name")));
        var route = trip.QuerySelector(".route-map__route")!;
        Assert.Equal(("107", "317"), (route.GetAttribute("x1"), route.GetAttribute("x2")));
        Assert.Contains("0.22 ISK", trip.QuerySelector(".route-map__profit")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("left per piece after 7.5% sales tax", trip.QuerySelector(".route-map__profit")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(3, trip.QuerySelectorAll(".route-map__price").Length);
        Assert.Empty(trip.QuerySelectorAll("[style]"));

        var none = document.Case("route-map--no-trip");
        Assert.True(none.QuerySelector(".route-map__profit")!.HasAttribute("hidden"));
        Assert.False(none.QuerySelector(".route-map__route")!.HasAttribute("x1"));
        Assert.Empty(none.QuerySelectorAll("[data-lit='true']"));
        Assert.Null(none.QuerySelector("h1"));

        var opening = document.Case("route-map--opening");
        Assert.Equal("EVE Online item prices", opening.QuerySelector("h1")!.TextContent);
        Assert.NotNull(opening.QuerySelector(".breadcrumb"));
        Assert.Equal("The best trip", opening.QuerySelector("h2")!.TextContent);
    }
}
