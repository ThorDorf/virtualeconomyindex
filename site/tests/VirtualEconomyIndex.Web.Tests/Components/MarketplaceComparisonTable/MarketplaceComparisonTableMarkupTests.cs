using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.MarketplaceComparisonTable;

/// <summary>Markup of every MarketplaceComparisonTable case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class MarketplaceComparisonTableMarkupTests : IDisposable
{
    private const string Page = "marketplace-comparison-table";

    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    private static string[] MarketplaceNames(AngleSharp.Dom.IElement stage) =>
        stage.QuerySelectorAll("tbody th .marketplace-comparison-table__marketplace > a").Select(link => link.TextContent).ToArray();

    [Fact]
    public async Task Eight_offers_render_in_the_order_given_with_five_columns_and_the_lowest_badge_on_the_cheapest_total()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var stage = document.Case(Page + "--eight-offers");

        Assert.Equal(
            ["Skinport", "White.market", "DMarket", "Waxpeer", "BitSkins", "Market.CSGO", "CSFloat", "Steam Community Market"],
            MarketplaceNames(stage));
        Assert.Equal(
            ["Marketplace", "Lowest ask", "Highest bid", "After fees", "Link"],
            stage.QuerySelectorAll("thead th").Select(header => header.TextContent));
        var lowest = stage.QuerySelectorAll("tbody tr").Where(row => row.QuerySelectorAll(".badge").Any(badge => badge.TextContent == "Lowest")).ToArray();
        Assert.Single(lowest);
        Assert.Contains("Skinport", lowest[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("badge--neutral", lowest[0].QuerySelector(".badge")!.ClassList);
        Assert.Equal("AK-47 | Redline (Field-Tested) prices by marketplace", stage.QuerySelector("caption")!.TextContent);
    }

    [Fact]
    public async Task Every_dearer_offer_says_what_it_costs_more_than_the_cheapest()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var rows = document.Case(Page + "--eight-offers").QuerySelectorAll("tbody tr");

        Assert.Null(rows[0].QuerySelector(".marketplace-comparison-table__difference"));
        Assert.StartsWith("+$", rows[^1].QuerySelector(".marketplace-comparison-table__difference")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Column_priorities_follow_the_task()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var headers = document.Case(Page + "--eight-offers").QuerySelectorAll("thead th");

        Assert.DoesNotContain(headers[0].ClassList, name => name.StartsWith("data-table__priority", StringComparison.Ordinal));
        Assert.DoesNotContain(headers[1].ClassList, name => name.StartsWith("data-table__priority", StringComparison.Ordinal));
        Assert.Contains("data-table__priority-3", headers[2].ClassList);
        Assert.Contains("data-table__priority-2", headers[3].ClassList);
        Assert.DoesNotContain(headers[4].ClassList, name => name.StartsWith("data-table__priority", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Affiliate_status_changes_neither_order_nor_badge()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var original = document.Case(Page + "--affiliate-and-plain");
        var swapped = document.Case(Page + "--affiliate-swapped");

        Assert.Equal(MarketplaceNames(original), MarketplaceNames(swapped));
        static string LowestRow(AngleSharp.Dom.IElement stage) =>
            stage.QuerySelectorAll("tbody tr").Single(row => row.QuerySelectorAll(".badge").Any(badge => badge.TextContent == "Lowest")).QuerySelector("th a")!.TextContent;
        Assert.Equal(LowestRow(original), LowestRow(swapped));
    }

    [Fact]
    public async Task Affiliate_links_are_sponsored_and_labelled_and_plain_links_are_not()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var rows = document.Case(Page + "--affiliate-and-plain").QuerySelectorAll("tbody tr");
        var plain = rows[0].QuerySelector("a.button")!;
        var affiliate = rows[1].QuerySelector("a.button")!;

        Assert.Equal("nofollow noopener", plain.GetAttribute("rel"));
        Assert.Null(rows[0].QuerySelector(".affiliate-label"));
        Assert.Equal("sponsored nofollow noopener", affiliate.GetAttribute("rel"));
        Assert.Equal("Affiliate link", rows[1].QuerySelector(".affiliate-label")!.TextContent);
    }

    [Fact]
    public async Task Every_outbound_link_opens_a_new_tab_says_so_and_names_the_marketplace()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var links = document.Case(Page + "--eight-offers").QuerySelectorAll("a.button");

        Assert.Equal(8, links.Length);
        Assert.All(links, link =>
        {
            Assert.Equal("_blank", link.GetAttribute("target"));
            Assert.Equal(" (opens in a new tab)", link.QuerySelector(".visually-hidden")!.TextContent);
            Assert.Equal("true", link.QuerySelector(".marketplace-comparison-table__action-short")!.GetAttribute("aria-hidden"));
            Assert.StartsWith("View on ", link.QuerySelector(".marketplace-comparison-table__action-text")!.TextContent, StringComparison.Ordinal);
            Assert.Contains("button--secondary", link.ClassList);
            Assert.Contains("button--small", link.ClassList);
        });
        Assert.Contains("View on Steam Community Market", links[7].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sponsored_row_has_the_badge_and_keeps_its_price_position()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var stage = document.Case(Page + "--sponsored-row");

        Assert.Equal(["Skinport", "White.market", "CSFloat"], MarketplaceNames(stage));
        Assert.Contains(stage.QuerySelectorAll("tbody tr")[1].QuerySelectorAll(".badge"), badge => badge.TextContent == "Sponsored");
    }

    [Fact]
    public async Task A_stale_row_is_marked_stale()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var rows = document.Case(Page + "--stale-row").QuerySelectorAll("tbody tr");

        Assert.Null(rows[0].GetAttribute("data-state"));
        Assert.Equal("stale", rows[1].GetAttribute("data-state"));
        Assert.NotNull(rows[1].QuerySelector(".freshness-badge--stale"));
    }

    [Fact]
    public async Task A_missing_bid_prints_the_missing_value_and_missing_listings_are_not_mentioned()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var rowWithoutBid = document.Case(Page + "--eight-offers").QuerySelectorAll("tbody tr")[1];
        var rowWithoutListings = document.Case(Page + "--missing-bid").QuerySelectorAll("tbody tr")[1];

        Assert.Contains("No data", rowWithoutBid.Children[2].TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("listings", rowWithoutListings.Children[0].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_column_that_says_nothing_new_is_left_out()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        // One offer whose marketplace adds no buyer fee; two offers without any bid.
        var withoutFees = document.Case(Page + "--one-offer");
        var withoutBids = document.Case(Page + "--missing-bid");

        Assert.DoesNotContain(withoutFees.QuerySelectorAll("thead th"), header => header.TextContent.Trim() == "After fees");
        Assert.Null(withoutFees.QuerySelector(".marketplace-comparison-table__note"));
        Assert.DoesNotContain(withoutBids.QuerySelectorAll("thead th"), header => header.TextContent.Trim() == "Highest bid");
        Assert.Contains(withoutBids.QuerySelectorAll("thead th"), header => header.TextContent.Trim() == "After fees");
    }

    [Fact]
    public async Task The_mobile_summary_line_holds_the_price_after_fees_and_the_listings()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var summary = document.Case(Page + "--eight-offers").QuerySelector(".marketplace-comparison-table__summary")!;

        Assert.StartsWith("After fees $31.20 · 1,204 listings · ", summary.TextContent, StringComparison.Ordinal);
        Assert.NotNull(summary.QuerySelector("time.relative-time"));
    }

    [Fact]
    public async Task Below_the_table_a_link_explains_the_price_after_fees()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        var stage = document.Case(Page + "--eight-offers");

        Assert.Contains(stage.QuerySelectorAll(".marketplace-comparison-table__note a"), link => link.GetAttribute("href") == "/methodology/price/");
    }

    [Fact]
    public async Task Empty_shows_the_empty_state()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, Page);

        Assert.NotNull(document.Case(Page + "--empty").QuerySelector("tbody .empty-state"));
    }
}
