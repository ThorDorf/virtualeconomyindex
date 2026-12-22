using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Case;

/// <summary>Unit tests of the case page body and context (task WEB-027, convention W12 a) with fake read models.</summary>
public sealed class CasePageBodyBuilderTests : IDisposable
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    private CasePageBodyBuilder CreateBuilder(IOutboundMarketplaceLinkBuilder? linkBuilder = null) => new(
        linkBuilder ?? new FakeLinkBuilder(),
        factory.Services.GetRequiredService<IDisplayFormatter>(),
        factory.Services.GetRequiredService<IStringLocalizer<CaseModel>>(),
        Options.Create(new CasePageOptions()),
        factory.Services.GetRequiredService<IItemPictureColour>());

    private static PriceReadModel Price(decimal amount, string? marketplace = null) =>
        new(amount, "USD", marketplace, marketplace?.ToLowerInvariant(), ObservedAtUtc);

    private static ContainerPageReadModel Container(
        ItemStatus status = ItemStatus.Active,
        PriceReadModel? reference = null,
        ContainerPageValuationReadModel? valuation = null) => new(
        new ContainerPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
        new ContainerPageContainerReadModel(5, ContainerType.Case, null, 9, "Kilowatt Case", "kilowatt-case", null, null, new DateOnly(2025, 2, 6), status),
        IndexState.Indexable,
        reference,
        null,
        [],
        valuation,
        [],
        []);

    private static MarketplaceComparisonRowReadModel Row(string name, decimal total) => new(
        1, name, name, name.ToLowerInvariant(), MarketplaceType.PeerToPeer, Price(total, name), 0m, Price(total, name), 10, null, null, true, null, PriceFreshness.Current);

    private static CasePageContext Context(ContainerPageReadModel container, params MarketplaceComparisonRowReadModel[] rows) =>
        new(container, new MarketplaceComparisonReadModel(3, rows), ChartRange.NinetyDays, "kilowatt-case");

    [Fact]
    public void The_stage_holds_the_price_the_average_contents_next_to_the_full_cost_and_the_best_offer()
    {
        var valuation = new ContainerPageValuationReadModel(0.80m, 3.39m, 0.236m, 1m, ObservedAtUtc);
        var context = Context(Container(reference: Price(0.90m), valuation: valuation), Row("Skinport", 0.88m)) with { ChangePercent24Hours = 1.5m };

        var body = CreateBuilder().Build(context, [], "Kilowatt Case", "alt");

        Assert.Equal("Kilowatt Case", body.Stage.Name);
        Assert.Equal("$0.90", body.Stage.Number);
        Assert.Equal(1.5m, body.Stage.ChangePercent);
        Assert.Equal("What is inside is worth $0.80 on average. Opening one costs $3.39. It is in the active drop pool.", body.Stage.Lead);
        Assert.Equal("Skinport", body.CheapestOffer!.Name);
        Assert.Equal("/go/skinport/kilowatt-case/kilowatt-case/ItemSummary/", body.CheapestLink!.Url);
        Assert.Equal(ObservedAtUtc, body.DataUpdatedAtUtc);
        Assert.Null(body.Stage.Points);
        Assert.Null(body.Stage.Choices);
    }

    [Fact]
    public void The_price_history_is_the_line_of_the_stage_with_the_free_ranges_beside_it()
    {
        ChartPoint[] series = [new(new DateOnly(2026, 12, 31), 0.80m), new(new DateOnly(2027, 1, 1), 0.90m)];
        var section = new RenderedPageSection(500, "partial", new PriceHistoryModel("Price history", series, "summary", ChartRange.NinetyDays, [], null));

        var body = CreateBuilder().Build(Context(Container(reference: Price(0.90m)), Row("Skinport", 0.90m)), [section], "h", "alt");

        Assert.Equal(series, body.Stage.Points);
        Assert.Equal(3, body.Stage.Choices!.Count);
        Assert.Equal("/cs2/cases/kilowatt-case/", Assert.Single(body.Stage.Choices, choice => choice.IsCurrent).Url);
    }

    [Fact]
    public void Every_marketplace_link_uses_the_comparison_table_placement_and_keeps_the_read_model_order()
    {
        var context = Context(Container(reference: Price(0.90m)), Row("Skinport", 0.90m), Row("DMarket", 0.95m));

        var body = CreateBuilder(new FakeLinkBuilder(["dmarket"])).Build(context, [], "h", "alt");

        Assert.Equal(["Skinport", "DMarket"], body.Offers.Select(offer => offer.Name));
        Assert.Equal("/go/skinport/kilowatt-case/kilowatt-case/ComparisonTable/", body.Offers[0].OutboundUrl);
        Assert.False(body.Offers[0].IsAffiliate);
        Assert.True(body.Offers[1].IsAffiliate);
    }

    [Fact]
    public void Without_a_current_price_the_stage_says_last_known_price_and_has_no_change_or_offer()
    {
        var body = CreateBuilder().Build(Context(Container(reference: Price(0.90m))) with { ChangePercent24Hours = 1.5m }, [], "h", "alt");

        Assert.Equal("Last known price, 1 Jan 2027", body.Stage.Note);
        Assert.Null(body.Stage.ChangePercent);
        Assert.Null(body.Stage.UpdatedAt);
        Assert.Null(body.CheapestLink);
        Assert.Empty(body.Offers);
    }

    [Theory]
    [InlineData(ItemStatus.Active, "It is in the active drop pool.")]
    [InlineData(ItemStatus.Discontinued, "It no longer drops in the game.")]
    [InlineData(ItemStatus.Untradable, "It cannot be traded.")]
    public void Without_a_valuation_and_a_price_the_stage_only_tells_the_drop_status(ItemStatus status, string expectedLead)
    {
        var body = CreateBuilder().Build(Context(Container(status)), [], "h", "alt");

        Assert.Equal(expectedLead, body.Stage.Lead);
        Assert.Null(body.Stage.Number);
    }

    [Fact]
    public async Task The_context_uses_the_default_variant_of_the_container_for_the_comparison()
    {
        var comparison = new FakeComparisonQuery();
        var factoryUnderTest = new CasePageContextFactory(
            new FakeContainerQuery(Container(reference: Price(0.90m))),
            new FakeItemQuery(hasVariant: true),
            comparison);

        var context = await factoryUnderTest.CreateAsync("cs2", "kilowatt-case", ChartRange.NinetyDays, CancellationToken.None);

        Assert.NotNull(context);
        Assert.Equal(3, comparison.RequestedVariantIdentifier);
        Assert.Equal("kilowatt-case", context.VariantSlug);
    }

    [Fact]
    public async Task An_unknown_container_has_no_context_and_a_container_without_a_variant_has_no_comparison()
    {
        var unknown = new CasePageContextFactory(new FakeContainerQuery(null), new FakeItemQuery(hasVariant: true), new FakeComparisonQuery());
        Assert.Null(await unknown.CreateAsync("cs2", "nothing", ChartRange.NinetyDays, CancellationToken.None));

        var withoutVariant = new CasePageContextFactory(new FakeContainerQuery(Container()), new FakeItemQuery(hasVariant: false), new FakeComparisonQuery());
        var context = await withoutVariant.CreateAsync("cs2", "kilowatt-case", ChartRange.NinetyDays, CancellationToken.None);
        Assert.NotNull(context);
        Assert.Null(context.Comparison);
    }

    private sealed class FakeContainerQuery(ContainerPageReadModel? result) : IContainerPageQuery
    {
        public Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken) => Task.FromResult(result);
    }

    private sealed class FakeItemQuery(bool hasVariant) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
        {
            var variants = hasVariant
                ? new[] { new ItemPageVariantReadModel(3, "kilowatt-case", "kilowatt-case", null, Price(0.90m), null, 4, null, null, null, null, null, 100, 90m) }
                : [];
            return Task.FromResult<ItemPageReadModel?>(new ItemPageReadModel(
                new ItemPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
                new ItemPageItemReadModel(9, "Kilowatt Case", "kilowatt-case", null, null, null, null, ItemStatus.Active, "container", ItemClassTemplate.Item, null, null, null),
                IndexState.Indexable,
                [],
                hasVariant ? 3 : null,
                variants,
                [],
                [],
                [],
                []));
        }
    }

    private sealed class FakeComparisonQuery : IMarketplaceComparisonQuery
    {
        public int? RequestedVariantIdentifier { get; private set; }

        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken)
        {
            RequestedVariantIdentifier = variantIdentifier;
            return Task.FromResult<MarketplaceComparisonReadModel?>(new MarketplaceComparisonReadModel(variantIdentifier, []));
        }
    }

    private sealed class FakeLinkBuilder(IReadOnlyCollection<string>? affiliateSlugs = null) : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement)
        {
            var isAffiliate = affiliateSlugs?.Contains(marketplaceSlug) ?? false;
            return new OutboundMarketplaceLink(
                $"/go/{marketplaceSlug}/{itemSlug}/{variantSlug}/{placement}/",
                isAffiliate,
                isAffiliate ? "sponsored nofollow noopener" : "nofollow noopener",
                isAffiliate ? "Affiliate link" : null);
        }
    }
}
