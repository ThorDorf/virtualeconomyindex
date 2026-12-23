using System.Net;
using AngleSharp.Dom;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Indexes.Index;

/// <summary>The index page rendered by the real Web host with fake read models and no database (WEB-040 acceptance).</summary>
public sealed class IndexPageRenderingTests
{
    private const string Path = "/indexes/sample-index/";

    [Fact]
    public async Task The_page_shows_the_value_the_chart_the_tiles_and_the_headings_in_order()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        Assert.Equal("Sample Index", Assert.Single(document.QuerySelectorAll("h1")).TextContent.Trim());
        Assert.Equal("1,044.50", document.QuerySelector("[data-stage] .price-display__value")!.TextContent);
        Assert.Equal("Last daily close: 1,042.37 on 19 Dec 2026", document.QuerySelector("[data-index-close]")!.TextContent);
        Assert.Equal(
            ["What moves it today", "In numbers", "What is in it", "How it is calculated", "Quote it", "The other indexes"],
            document.QuerySelectorAll("main h2[id]").Select(Text).ToList());
        Assert.NotNull(document.QuerySelector("[data-stage] svg"));
        Assert.Equal(10, document.QuerySelectorAll("#figures-heading ~ .price-history-table tbody tr").Length);
        var mover = Assert.Single(document.QuerySelectorAll("#movers-heading ~ ul > li"));
        Assert.Equal("/sample-game/items/item-one/", mover.QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal(
            ["7 day change", "All-time high", "All-time low", "Constituents", "Base date", "Last rebalance"],
            document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
        Assert.Contains("2 Nov 2026", document.QuerySelector("main dl.statistic-grid")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("/indexes/other-index/", Assert.Single(document.QuerySelectorAll("#other-indexes-heading ~ ul a")).GetAttribute("href"));
    }

    [Fact]
    public async Task The_citation_holds_the_value_and_date_of_the_last_close_and_the_absolute_address()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        var address = document.QuerySelector("link[rel='canonical']")!.GetAttribute("href");
        Assert.Equal(
            $"Virtual Economy Index, Sample Index, close of 2026-12-19: 1,042.37. {address} (Creative Commons Attribution 4.0)",
            document.QuerySelector("[data-citation]")!.TextContent);
    }

    [Fact]
    public async Task Without_a_current_value_the_headline_is_the_last_close()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage(currentValue: null));

        var document = await host.GetAsync(Path);

        Assert.Equal("1,042.37", document.QuerySelector("[data-stage] .price-display__value")!.TextContent);
    }

    [Fact]
    public async Task Before_the_first_close_there_is_no_close_line_and_no_citation()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage(withClose: false));

        var document = await host.GetAsync(Path);

        Assert.Null(document.QuerySelector("[data-index-close]"));
        Assert.Null(document.QuerySelector("[data-citation]"));
        Assert.Null(document.QuerySelector("#citation-heading"));
    }

    [Fact]
    public async Task A_constituent_shows_its_rank_item_link_weight_price_and_change()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        var rows = document.QuerySelectorAll("#constituents tbody tr");
        Assert.Equal(2, rows.Length);
        Assert.Equal("Item One (Field-Tested)", rows[0].QuerySelector("a")!.TextContent);
        Assert.Equal("/sample-game/items/item-one/", rows[0].QuerySelector("a")!.GetAttribute("href"));
        Assert.Contains("$31.20", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("5.0%", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("1.3%", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("Item Two", rows[1].QuerySelector("a")!.TextContent);
    }

    [Fact]
    public async Task The_market_capitalisation_index_is_shown_in_dollars_without_constituents_or_base_date()
    {
        var page = HubSamples.IndexPage(
            HubSamples.MarketCapitalisationSlug,
            currentValue: 4_210_000_000m,
            close: new(4_200_000_000m, new DateOnly(2026, 12, 19)),
            constituents: []);
        using var host = new HubTestHost(indexPage: page);

        var document = await host.GetAsync($"/indexes/{HubSamples.MarketCapitalisationSlug}/");

        Assert.Equal("$4.21B", document.QuerySelector("[data-stage] .price-display__value")!.TextContent);
        Assert.Contains("close of 2026-12-19: $4.20B.", document.QuerySelector("[data-citation]")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("$", document.QuerySelector("[data-stage] .stage-graph")!.GetAttribute("data-prefix"));
        Assert.Null(document.QuerySelector("#constituents"));
        Assert.DoesNotContain("Base date", document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label));
        Assert.DoesNotContain("points", document.QuerySelector("[data-stage]")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_download_link_and_its_data_node_appear_only_while_the_data_interface_is_on()
    {
        const string Address = "https://virtualeconomyindex.com/api/v1/indexes/sample-index/history.csv";
        using var closed = new HubTestHost(
            indexPage: HubSamples.IndexPage(),
            settings: new Dictionary<string, string?> { ["Features:PublicApi"] = "false" });
        using var open = new HubTestHost(
            indexPage: HubSamples.IndexPage(),
            settings: new Dictionary<string, string?> { ["Features:PublicApi"] = "true" });

        var closedDocument = await closed.GetAsync(Path);
        var openDocument = await open.GetAsync(Path);

        Assert.Null(closedDocument.QuerySelector($"a[href='{Address}']"));
        Assert.DoesNotContain("DataDownload", StructuredData(closedDocument), StringComparison.Ordinal);
        Assert.Equal("Daily closes (CSV)", openDocument.QuerySelector($"a[href='{Address}']")!.TextContent);
        Assert.Contains("DataDownload", StructuredData(openDocument), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_has_the_metadata_and_the_dataset_node_of_the_index_row()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        Assert.StartsWith("Sample Index: Value Today", document.Title, StringComparison.Ordinal);
        Assert.StartsWith("Sample Index tracks ", document.QuerySelector("meta[name='description']")!.GetAttribute("content"), StringComparison.Ordinal);
        Assert.EndsWith(Path, document.QuerySelector("link[rel='canonical']")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("\"Dataset\"", StructuredData(document), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_index_state_of_the_read_model_reaches_the_robots_meta()
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage(state: IndexState.NoIndex));

        var document = await host.GetAsync(Path);

        Assert.StartsWith("noindex", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_index_without_a_value_says_what_it_measures_and_prints_no_figures()
    {
        var page = HubSamples.IndexPage(state: IndexState.NoIndex, withClose: false);
        using var host = new HubTestHost(indexPage: page with
        {
            Index = page.Index with { CurrentValue = null, CurrentValueAtUtc = null, PreviousCloseValue = null },
            Constituents = [],
            Statistics = new IndexPageStatisticsReadModel(null, null, null, null, null, null, null, 0, null, 0),
        });

        var document = await host.GetAsync(Path);

        Assert.NotEmpty(document.QuerySelector(".item-stage__lead")!.TextContent.Trim());
        Assert.Equal("No value yet", Text(document.QuerySelector("[data-stage-note]")!));
        Assert.NotNull(document.QuerySelector("#methodology-heading"));
        Assert.Null(document.QuerySelector("#figures-heading"));
        Assert.DoesNotContain("\"Dataset\"", StructuredData(document), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/indexes/sample-index/?range=7-days", HttpStatusCode.OK)]
    [InlineData("/indexes/sample-index/?range=all", HttpStatusCode.NotFound)]
    [InlineData("/indexes/no-such-index/", HttpStatusCode.NotFound)]
    public async Task Only_a_live_index_and_an_open_range_are_found(string path, HttpStatusCode expected)
    {
        using var host = new HubTestHost(indexPage: HubSamples.IndexPage());

        Assert.Equal(expected, await host.GetStatusAsync(path));
    }

    /// <summary>The label of a tile without its methodology link.</summary>
    private static string Label(IElement term) => term.TextContent.Trim();

    private static string Text(IElement element) => element.TextContent.Trim();

    private static string StructuredData(IDocument document) => document.QuerySelector("script[type='application/ld+json']")!.TextContent;
}
