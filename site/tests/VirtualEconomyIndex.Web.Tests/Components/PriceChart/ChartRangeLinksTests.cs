using Microsoft.AspNetCore.Http;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PriceChart;

namespace VirtualEconomyIndex.Web.Tests.Components.PriceChart;

public sealed class ChartRangeLinksTests
{
    [Fact]
    public void The_five_links_have_the_values_in_display_order()
    {
        var links = ChartRangeLinks.Build("/items/ak-47/", QueryString.Empty, ChartRange.NinetyDays, []);

        Assert.Equal(["7-days", "30-days", "90-days", "1-year", "all"], links.Select(link => link.Value));
    }

    [Fact]
    public void Ninety_days_is_the_bare_url_and_every_link_ends_in_the_fragment()
    {
        var links = ChartRangeLinks.Build("/items/ak-47/", QueryString.Empty, ChartRange.NinetyDays, []);

        Assert.Equal("/items/ak-47/#chart", links[2].Url);
        Assert.Equal("/items/ak-47/?range=7-days#chart", links[0].Url);
        Assert.All(links, link => Assert.EndsWith("#chart", link.Url, StringComparison.Ordinal));
    }

    [Fact]
    public void Other_parameters_are_kept_and_an_existing_range_is_replaced()
    {
        var links = ChartRangeLinks.Build("/items/ak-47/", new QueryString("?currency=EUR&range=all"), ChartRange.All, []);

        Assert.Equal("/items/ak-47/?currency=EUR&range=30-days#chart", links[1].Url);
        Assert.Equal("/items/ak-47/?currency=EUR#chart", links[2].Url);
    }

    [Fact]
    public void Only_the_current_range_is_marked_current()
    {
        var links = ChartRangeLinks.Build("/x/", QueryString.Empty, ChartRange.SevenDays, []);

        Assert.Equal([true, false, false, false, false], links.Select(link => link.IsCurrent));
    }

    [Fact]
    public void A_locked_range_links_to_pricing()
    {
        var links = ChartRangeLinks.Build("/x/", QueryString.Empty, ChartRange.NinetyDays, [ChartRange.OneYear, ChartRange.All]);

        Assert.Equal(["/pricing/", "/pricing/"], links.Where(link => link.IsLocked).Select(link => link.Url));
        Assert.Equal(2, links.Count(link => link.IsLocked));
    }

    [Fact]
    public void The_current_range_cannot_be_locked()
    {
        Assert.Throws<ArgumentException>(() => ChartRangeLinks.Build("/x/", QueryString.Empty, ChartRange.All, [ChartRange.All]));
    }
}
