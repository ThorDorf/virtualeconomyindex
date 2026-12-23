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
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Tests.Components.TradingCard;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Item;

/// <summary>Unit tests of the item page body (task WEB-020, convention W12 a) with fake read models and a fake link builder.</summary>
public sealed class ItemPageBodyBuilderTests : IDisposable
{
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    private ItemPageBodyBuilder CreateBuilder(IOutboundMarketplaceLinkBuilder linkBuilder) => new(
        linkBuilder,
        factory.Services.GetRequiredService<IDisplayFormatter>(),
        factory.Services.GetRequiredService<IStringLocalizer<ItemModel>>(),
        Options.Create(new ItemPageOptions()),
        new FakeItemPictureColour(), TradingCardFactoryFixture.Create());

    private static PriceReadModel Price(decimal amount, string? marketplace = null) =>
        new(amount, "USD", marketplace, marketplace?.ToLowerInvariant(), ObservedAtUtc);

    private static ItemPageVariantReadModel Variant(int identifier, string slug, string attributesJson, PriceReadModel? lowest, int marketplaceCount = 4) =>
        new(identifier, slug, slug, attributesJson, Price(31.20m), lowest, marketplaceCount, null, 4.1m, -1.2m, null, null, 100, 3120m) { IsPageServed = true };

    private static ItemPageReadModel Item(params ItemPageVariantReadModel[] variants) => new(
        new ItemPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
        new ItemPageItemReadModel(7, "AK-47 | Redline", "ak-47-redline", null, null, null, null, ItemStatus.Active, "weapon", ItemClassTemplate.Item, "Classified", null, null),
        IndexState.Indexable,
        [new BreadcrumbEntryReadModel("Counter-Strike 2", "/cs2/")],
        variants.Length == 0 ? null : variants[0].Identifier,
        variants,
        [],
        [],
        [],
        []);

    private static MarketplaceComparisonRowReadModel Row(string name, decimal total) => new(
        1, name, name, name.ToLowerInvariant(), MarketplaceType.PeerToPeer, Price(total, name), 0m, Price(total, name), 10, null, null, true, null, PriceFreshness.Current);

    private static ItemPageContext Context(ItemPageReadModel item, params MarketplaceComparisonRowReadModel[] rows) =>
        new(item, item.Variants.Count == 0 ? null : item.Variants[0], false, new MarketplaceComparisonReadModel(1, rows), ChartRange.NinetyDays);

    private static readonly string FieldTested = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.FieldTested, IsStatTrak: false, IsSouvenir: false));
    private static readonly string StatTrakFieldTested = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.FieldTested, IsStatTrak: true, IsSouvenir: false));

    [Fact]
    public void Affiliate_status_changes_no_row_order()
    {
        var item = Item(Variant(1, "field-tested", FieldTested, Price(31.20m, "Skinport")));
        var context = Context(item, Row("Skinport", 31.20m), Row("DMarket", 31.52m), Row("CSFloat", 32.10m));

        var plain = CreateBuilder(new FakeLinkBuilder(affiliateSlugs: [])).Build(context, [], "AK-47 | Redline", "alt");
        var affiliate = CreateBuilder(new FakeLinkBuilder(affiliateSlugs: ["skinport", "csfloat"])).Build(context, [], "AK-47 | Redline", "alt");

        Assert.Equal(["Skinport", "DMarket", "CSFloat"], plain.Offers.Select(offer => offer.Name));
        Assert.Equal(plain.Offers.Select(offer => offer.Name), affiliate.Offers.Select(offer => offer.Name));
    }

    [Fact]
    public void Every_marketplace_link_uses_the_address_and_affiliate_status_the_link_builder_returned()
    {
        var item = Item(Variant(1, "field-tested", FieldTested, Price(31.20m, "Skinport")));
        var linkBuilder = new FakeLinkBuilder(affiliateSlugs: ["dmarket"]);

        var body = CreateBuilder(linkBuilder).Build(Context(item, Row("Skinport", 31.20m), Row("DMarket", 31.52m)), [], "h", "alt");

        Assert.Equal("/go/skinport/cs2/ak-47-redline/field-tested/ComparisonTable/", body.Offers[0].OutboundUrl);
        Assert.False(body.Offers[0].IsAffiliate);
        Assert.True(body.Offers[1].IsAffiliate);
        Assert.Equal("/go/skinport/cs2/ak-47-redline/field-tested/ItemSummary/", body.CheapestLink?.Url);
        Assert.Equal("nofollow noopener", body.CheapestLink?.Rel);
    }

    [Fact]
    public void Without_a_current_price_the_headline_says_last_known_price_and_the_changes_and_link_are_missing()
    {
        var item = Item(Variant(1, "field-tested", FieldTested, lowest: null));

        var body = CreateBuilder(new FakeLinkBuilder([])).Build(Context(item), [], "h", "alt");

        Assert.False(body.HasCurrentPrice);
        Assert.Equal("Last known price, 1 Jan 2027", body.LastKnownPriceText);
        Assert.Null(body.ChangePercent24Hours);
        Assert.Null(body.ChangePercent7Days);
        Assert.Null(body.CheapestLink);
        Assert.Equal(31.20m, body.HeadlineAmount);
    }

    [Fact]
    public void Offers_that_make_no_price_are_named_instead_of_an_empty_page()
    {
        var item = Item(Variant(1, "field-tested", FieldTested, lowest: null, marketplaceCount: 0) with { ReferencePrice = null });
        var builder = CreateBuilder(new FakeLinkBuilder([]));

        var one = builder.Build(Context(item, Row("CSFloat", 50_000m) with { Quantity = 1 }), [], "h", "alt");
        var more = builder.Build(Context(item, Row("CSFloat", 50_000m), Row("Waxpeer", 90_000m)), [], "h", "alt");

        Assert.Null(one.HeadlineAmount);
        Assert.Equal("One offer at $50,000 on CSFloat", one.OfferText);
        Assert.Equal("Cheapest offer $50,000 on CSFloat", more.OfferText);
        Assert.Null(builder.Build(Context(item), [], "h", "alt").OfferText);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Low_confidence_marks_a_price_on_one_or_two_marketplaces(int marketplaceCount, bool expected)
    {
        var item = Item(Variant(1, "field-tested", FieldTested, Price(31.20m, "Skinport"), marketplaceCount));

        var body = CreateBuilder(new FakeLinkBuilder([])).Build(Context(item), [], "h", "alt");

        Assert.Equal(expected, body.IsLowConfidence);
    }

    [Fact]
    public void Variant_cells_come_from_the_variant_attributes_with_their_variant_paths()
    {
        var item = Item(
            Variant(1, "field-tested", FieldTested, Price(31.20m, "Skinport")),
            Variant(2, "stattrak-field-tested", StatTrakFieldTested, Price(80m, "Skinport")),
            Variant(3, "broken", "not json", null));

        var cells = ItemPageBodyBuilder.BuildVariantCells(item);

        Assert.Equal(
            [
                new VariantCell(VariantQuality.Normal, VariantExterior.FieldTested, 31.20m, "/cs2/items/ak-47-redline/field-tested/", true, Slug: "field-tested"),
                new VariantCell(VariantQuality.StatTrak, VariantExterior.FieldTested, 31.20m, "/cs2/items/ak-47-redline/stattrak-field-tested/", true, Slug: "stattrak-field-tested"),
            ],
            cells);
    }

    [Fact]
    public void A_variant_whose_page_is_not_served_keeps_its_price_and_has_no_path()
    {
        var item = Item(Variant(1, "field-tested", FieldTested, Price(31.20m, "Skinport")) with { IsPageServed = false });

        Assert.Equal(
            new VariantCell(VariantQuality.Normal, VariantExterior.FieldTested, 31.20m, null, true, Slug: "field-tested"),
            Assert.Single(ItemPageBodyBuilder.BuildVariantCells(item)));
    }

    [Theory]
    [InlineData("Classified", RarityGrade.Classified)]
    [InlineData("Mil-Spec Grade", RarityGrade.MilSpec)]
    [InlineData("Consumer Grade", RarityGrade.Consumer)]
    [InlineData("Covert", RarityGrade.Covert)]
    [InlineData("Contraband", null)]
    [InlineData(null, null)]
    public void Rarity_names_map_to_the_seven_grades(string? name, RarityGrade? expected)
    {
        Assert.Equal(expected, ItemPageBodyBuilder.ParseRarity(name));
    }

    [Theory]
    [InlineData(null, true, ChartRange.NinetyDays)]
    [InlineData("7-days", true, ChartRange.SevenDays)]
    [InlineData("30-days", true, ChartRange.ThirtyDays)]
    [InlineData("90-days", true, ChartRange.NinetyDays)]
    [InlineData("1-year", false, ChartRange.SevenDays)]
    [InlineData("", false, ChartRange.SevenDays)]
    public void Only_three_ranges_are_accepted(string? value, bool expected, ChartRange expectedRange)
    {
        var accepted = ItemPageContextFactory.TryParseRange(value, out var range);

        Assert.Equal(expected, accepted);
        if (expected)
        {
            Assert.Equal(expectedRange, range);
        }
    }

    private sealed class FakeLinkBuilder(IReadOnlyCollection<string> affiliateSlugs) : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement)
        {
            var isAffiliate = affiliateSlugs.Contains(marketplaceSlug);
            return new OutboundMarketplaceLink(
                $"/go/{marketplaceSlug}/{itemSlug}/{variantSlug}/{placement}/",
                isAffiliate,
                isAffiliate ? "sponsored nofollow noopener" : "nofollow noopener",
                isAffiliate ? "Affiliate link" : null);
        }
    }
}
