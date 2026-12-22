using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Profile;

/// <summary>Unit tests of the marketplace profile page model (task WEB-036, convention W12 a) with fake read models.</summary>
public sealed class MarketplaceProfileModelTests : IDisposable
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    private static MarketplacePageReadModel Marketplace(
        bool confirmed = true,
        IndexState state = IndexState.Indexable,
        string name = "Skinport",
        IReadOnlyList<MarketplacePageCheapestSharePointReadModel>? history = null,
        IReadOnlyList<MarketplacePageCoverageReadModel>? coverage = null,
        IReadOnlyList<MarketplacePageCheapestItemReadModel>? cheapest = null) => new(
        new MarketplacePageMarketplaceReadModel(3, name, name, "skinport", "https://skinport.com/", MarketplaceType.PeerToPeer, default),
        state,
        new MarketplaceFeeSettings(
            name,
            new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, 12m, 0m, 2.5m),
            MarketplaceFeeNotes.None,
            confirmed ? new DateOnly(2026, 12, 18) : null,
            confirmed ? "https://skinport.com/fees" : null,
            confirmed),
        coverage ?? [new MarketplacePageCoverageReadModel("cs2", "Counter-Strike 2", 1200, 2000)],
        0.25m,
        history ?? [],
        cheapest ?? [],
        null,
        []);

    private MarketplaceProfileModel CreateModel(MarketplacePageReadModel? readModel, string queryString = "")
    {
        var services = factory.Services;
        var model = new MarketplaceProfileModel(
            new FakeQuery(readModel),
            new FakeListQuery(),
            new PageSectionLoader<MarketplaceProfileContext>([], NullLogger<PageSectionLoader<MarketplaceProfileContext>>.Instance),
            new FixedIndexStates("/marketplaces/hidden-vs-skinport/"),
            services.GetRequiredService<IPagePatternBuilder>(),
            services.GetRequiredService<IWebPageNodeBuilder>(),
            new FakeLinkBuilder(),
            services.GetRequiredService<IDisplayFormatter>(),
            services.GetRequiredService<IStringLocalizer<MarketplaceProfileModel>>(),
            Options.Create(new MarketplaceProfileOptions()));
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString) } },
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }

    private static Task<IActionResult> GetAsync(MarketplaceProfileModel model, string? range = null) =>
        model.OnGetAsync("skinport", range, CancellationToken.None);

    [Fact]
    public async Task An_unknown_marketplace_is_not_found() =>
        Assert.IsType<NotFoundResult>(await GetAsync(CreateModel(null)));

    [Theory]
    [InlineData("1-year")]
    [InlineData("all")]
    [InlineData("yesterday")]
    public async Task A_range_outside_the_free_ranges_is_not_found(string range) =>
        Assert.IsType<NotFoundResult>(await GetAsync(CreateModel(Marketplace()), range));

    [Theory]
    [InlineData(IndexState.Indexable)]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Hidden)]
    public async Task The_metadata_takes_the_index_state_from_the_read_model(IndexState state)
    {
        var model = CreateModel(Marketplace(state: state));

        Assert.IsType<PageResult>(await GetAsync(model));

        Assert.Equal(state, model.Metadata.IndexState);
        Assert.Equal("/marketplaces/skinport/", model.Metadata.CanonicalPath);
        Assert.Equal("Skinport", model.Heading);
        Assert.StartsWith("Skinport Fees", model.Metadata.Title, StringComparison.Ordinal);
        Assert.Equal(
            [("Home", "/"), ("Marketplaces", "/marketplaces/"), ("Skinport", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Equal(["marketplace:3"], model.Metadata.CacheTags);
        Assert.Equal(WebPageTypes.MarketplaceProfile, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal("WebPage", (string?)Assert.Single(model.Metadata.StructuredData)["@type"]);
    }

    [Theory]
    [InlineData("DMarket")]
    [InlineData("Skinport")]
    [InlineData("White.market")]
    [InlineData("Steam Community Market")]
    public async Task The_description_has_the_length_the_playbook_asks_for(string name)
    {
        var model = CreateModel(Marketplace(name: name));

        await GetAsync(model);

        Assert.InRange(model.Metadata.Description.Length, PatternLengthLimits.DescriptionMinimum, PatternLengthLimits.DescriptionMaximum);
    }

    [Fact]
    public async Task Confirmed_fees_show_amounts_and_the_date_they_were_checked_on_every_row()
    {
        var model = CreateModel(Marketplace());

        await GetAsync(model);

        Assert.Equal(["Seller fee", "Buyer fee", "Deposit fee", "Withdrawal fee"], model.FeeRows.Select(row => row.Name));
        Assert.All(model.FeeRows, row => Assert.Equal("18 Dec 2026", row.LastChecked));
        Assert.Equal("12.0%", model.FeeRows[0].Amount);
        Assert.Equal("1,200", Assert.Single(model.CoverageRows).PricedCount);
        Assert.Equal("/go/skinport/?placement=MarketplaceProfile", model.VisitLink.Url);
    }

    [Fact]
    public async Task Unconfirmed_fees_are_never_shown_as_numbers()
    {
        var model = CreateModel(Marketplace(confirmed: false));

        await GetAsync(model);

        Assert.Empty(model.FeeRows);
    }

    [Fact]
    public async Task The_stage_shows_the_share_and_each_other_marketplace_with_prices_leads_to_its_comparison()
    {
        var model = CreateModel(Marketplace());

        await GetAsync(model);

        Assert.Equal("25.0%", model.Stage.Number);
        Assert.Equal(["Waxpeer", "Hidden", "Alpha"], model.Bars.Select(bar => bar.Name));
        Assert.Equal(["/marketplaces/skinport-vs-waxpeer/", null, "/marketplaces/alpha-vs-skinport/"], model.Bars.Select(bar => bar.Url));
    }

    [Fact]
    public async Task Without_a_share_the_stage_has_no_number()
    {
        var model = CreateModel(Marketplace() with { CheapestShare = 0m });

        await GetAsync(model);

        Assert.Null(model.Stage.Number);
    }

    [Fact]
    public async Task Without_history_coverage_or_prices_the_sections_and_the_updated_line_are_omitted()
    {
        var model = CreateModel(Marketplace(coverage: []));

        await GetAsync(model);

        Assert.Null(model.PriceLevel);
        Assert.Empty(model.CoverageRows);
        Assert.Null(model.DataUpdatedAtUtc);
        Assert.Null(model.Metadata.ContentModifiedAtUtc);
    }

    [Fact]
    public async Task The_data_updated_instant_is_the_newest_price_observation()
    {
        var price = new PriceReadModel(1m, "USD", "Skinport", "skinport", ObservedAtUtc);
        var older = price with { ObservedAtUtc = ObservedAtUtc.AddHours(-1) };
        var model = CreateModel(Marketplace(cheapest:
        [
            new MarketplacePageCheapestItemReadModel("A", "a", "v", "v", older, older, 0m),
            new MarketplacePageCheapestItemReadModel("B", "b", "v", "v", price, price, 0m),
        ]));

        await GetAsync(model);

        Assert.Equal(ObservedAtUtc, model.DataUpdatedAtUtc);
        Assert.Equal(ObservedAtUtc, model.Metadata.ContentModifiedAtUtc);
    }

    [Theory]
    [InlineData(null, 90)]
    [InlineData("30-days", 30)]
    [InlineData("7-days", 7)]
    public async Task The_price_level_holds_the_points_of_the_range_as_percentages(string? range, int expectedPoints)
    {
        var history = Enumerable.Range(0, 120)
            .Select(day => new MarketplacePageCheapestSharePointReadModel(new DateOnly(2026, 9, 1).AddDays(day), 0.25m))
            .ToList();
        var model = CreateModel(Marketplace(history: history));

        await GetAsync(model, range);

        Assert.NotNull(model.PriceLevel);
        Assert.Equal(expectedPoints, model.PriceLevel.Points.Count);
        Assert.All(model.PriceLevel.Points, point => Assert.Equal(25m, point.Value));
    }

    private sealed class FakeListQuery : IMarketplaceListQuery
    {
        public Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new MarketplaceListReadModel(
        [
            Entry(3, "Skinport", 100, 0.25m),
            Entry(4, "Alpha", 100, 0.05m),
            Entry(5, "Waxpeer", 100, 0.7m),
            Entry(6, "Without prices", 0, 0m),
            Entry(7, "Hidden", 100, 0.1m),
        ]));

        private static MarketplaceListEntryReadModel Entry(short identifier, string name, int coverage, decimal share) => new(
            identifier,
            name,
            name,
            name.ToLowerInvariant().Replace(' ', '-'),
            "https://example.invalid/",
            MarketplaceType.PeerToPeer,
            new MarketplaceFeeSettings(name, new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, 0m, 0m, 0m), MarketplaceFeeNotes.None, null, null, false),
            coverage,
            0,
            share,
            ObservedAtUtc);
    }

    private sealed class FakeQuery(MarketplacePageReadModel? readModel) : IMarketplacePageQuery
    {
        public Task<MarketplacePageReadModel?> GetAsync(string marketplaceSlug, CancellationToken cancellationToken) =>
            Task.FromResult(readModel);
    }

    private sealed class FakeLinkBuilder : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement) =>
            new($"/go/{marketplaceSlug}/?placement={placement}", false, "nofollow", null);
    }
}
