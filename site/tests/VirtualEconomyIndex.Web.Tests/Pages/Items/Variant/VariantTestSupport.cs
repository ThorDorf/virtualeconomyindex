using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;
using VirtualEconomyIndex.Web.Tests.Components.TradingCard;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

/// <summary>Fakes and builders of the variant page tests; the pattern builder, the formatter and the localisers are the real ones.</summary>
internal static class VariantTestSupport
{
    public static readonly DateTime ObservedAtUtc = new(2026, 12, 16, 13, 55, 0, DateTimeKind.Utc);

    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .AddSingleton<IImageAlternativeTextBuilder, ImageAlternativeTextBuilder>()
        .BuildServiceProvider();

    public static IStringLocalizer<T> Localizer<T>() => Services.GetRequiredService<IStringLocalizer<T>>();

    public static PriceReadModel Price(decimal amount, string? marketplace = "Skinport") =>
        new(amount, "USD", marketplace, marketplace?.ToLowerInvariant(), ObservedAtUtc);

    public static ItemPageVariantReadModel MakeVariant(int identifier, string slug, string label, PriceReadModel? lowest, decimal? change30Days = -4.1m, int? liquidity = 70) =>
        new(identifier, slug, label, null, Price(31.20m, null), lowest, lowest is null ? 0 : 4, null, 0.8m, 5.1m, change30Days, liquidity, 1200, 31200m) { IsPageServed = true };

    public static ItemPageReadModel MakeItem(params ItemPageVariantReadModel[] variants) => new(
        new ItemPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
        new ItemPageItemReadModel(7, "AK-47 | Redline", "ak-47-redline", "steam-key", null, null, null, ItemStatus.Active, "weapon", ItemClassTemplate.Item, "Classified", null, null),
        IndexState.Indexable,
        [new BreadcrumbEntryReadModel("Counter-Strike 2", "/cs2/"), new BreadcrumbEntryReadModel("Rifles", "/cs2/rifles/"), new BreadcrumbEntryReadModel("AK-47 | Redline", "/cs2/items/ak-47-redline/")],
        variants.Length == 0 ? null : variants[0].Identifier,
        variants,
        [],
        [],
        [],
        []);

    public static MarketplaceComparisonRowReadModel Row(string name, decimal total) => new(
        1, name, name, name.ToLowerInvariant(), MarketplaceType.PeerToPeer, Price(total, name), 0m, Price(total, name), 10, null, null, true, null, PriceFreshness.Current);

    public static ItemPageReadModel StandardItem() => MakeItem(
        MakeVariant(1, "factory-new", "Factory New", Price(60m)),
        MakeVariant(2, "field-tested", "Field-Tested", Price(31.20m)),
        MakeVariant(3, "battle-scarred", "Battle-Scarred", null, change30Days: null, liquidity: null));

    public static VariantPageReadModel VariantPage(ItemPageReadModel item, int variantIdentifier, IndexState state, params MarketplaceComparisonRowReadModel[] rows)
    {
        var variant = item.Variants.Single(candidate => candidate.Identifier == variantIdentifier);
        return new VariantPageReadModel(
            new VariantPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new VariantPageItemReadModel(item.Item.Identifier, item.Item.Name, item.Item.Slug, null, null),
            new VariantPageVariantReadModel(variant.Identifier, variant.Slug, variant.Label, null, null),
            state,
            variant.ReferencePrice,
            null,
            variant.LiquidityScore,
            variant.ChangePercent24Hours,
            variant.ChangePercent7Days,
            variant.ChangePercent30Days,
            rows,
            []);
    }

    public static ItemPageContext Context(ItemPageReadModel item, int variantIdentifier, bool isVariantPage = true) =>
        new(item, item.Variants.Single(candidate => candidate.Identifier == variantIdentifier), isVariantPage, new MarketplaceComparisonReadModel(variantIdentifier, []), ChartRange.NinetyDays);

    public static VariantModel CreateModel(
        VariantPageReadModel? variantPage,
        ItemPageReadModel? item,
        FakeProductNodeBuilder? productNodeBuilder = null,
        string? imageUrl = null,
        string queryString = "")
    {
        var linkBuilder = new FakeLinkBuilder();
        var formatter = DisplayFormatterFactory.Create();
        var itemOptions = Options.Create(new ItemPageOptions());
        var sections = new IPageSection<ItemPageContext>[]
        {
            new ParentItemLinkSection(Localizer<ParentItemLinkSection>()),
            new OtherVariantsSection(formatter, Localizer<OtherVariantsSection>()),
        };
        var model = new VariantModel(
            new FakeVariantPageQuery(variantPage),
            new ItemPageContextFactory(new FakeItemPageQuery(item), new FakeComparisonQuery(), new FakeIndexStates()),
            new ItemPageBodyBuilder(linkBuilder, formatter, Localizer<ItemModel>(), itemOptions, new FakeItemPictureColour(), TradingCardFactoryFixture.Create()),
            new PageSectionLoader<ItemPageContext>(sections, NullLogger<PageSectionLoader<ItemPageContext>>.Instance),
            Services.GetRequiredService<IPagePatternBuilder>(),
            Services.GetRequiredService<IImageAlternativeTextBuilder>(),
            productNodeBuilder ?? new FakeProductNodeBuilder(),
            new ShareCardLinks(new ConfigurationBuilder().Build()),
            new FakeImageUrlProvider(imageUrl),
            formatter,
            Localizer<VariantModel>(),
            itemOptions,
            Options.Create(new SeoOptions()));
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString.Length == 0 ? string.Empty : "?" + queryString) } },
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }

    public sealed class FakeVariantPageQuery(VariantPageReadModel? page) : IVariantPageQuery
    {
        public List<(string GameSlug, string ItemSlug, string VariantSlug)> Calls { get; } = [];

        public Task<VariantPageReadModel?> GetAsync(string gameSlug, string itemSlug, string variantSlug, CancellationToken cancellationToken)
        {
            Calls.Add((gameSlug, itemSlug, variantSlug));
            return Task.FromResult(page);
        }
    }

    public sealed class FakeItemPageQuery(ItemPageReadModel? item) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) => Task.FromResult(item);
    }

    /// <summary>Every page is served except the list page of the rifles.</summary>
    public sealed class FakeIndexStates : IPageIndexStateResolver
    {
        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(urlPath == "/cs2/rifles/" ? IndexState.Hidden : IndexState.Indexable);
    }

    public sealed class FakeComparisonQuery : IMarketplaceComparisonQuery
    {
        public int CallCount { get; private set; }

        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult<MarketplaceComparisonReadModel?>(new MarketplaceComparisonReadModel(variantIdentifier, []));
        }
    }

    public sealed class FakeLinkBuilder : IOutboundMarketplaceLinkBuilder
    {
        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement) =>
            new($"/go/{marketplaceSlug}/{itemSlug}/{variantSlug}/{placement}/", false, "nofollow noopener", null);
    }

    public sealed class FakeImageUrlProvider(string? url) : IItemImageUrlProvider
    {
        public ItemImageMode Mode => default;

        public string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default) => url;
    }

    /// <summary>Records the facts it is given and answers with a <c>WebPage</c> node, and a <c>Product</c> node when the facts carry a price.</summary>
    public sealed class FakeProductNodeBuilder : IProductNodeBuilder
    {
        public ProductFacts? Facts { get; private set; }

        public IReadOnlyList<JsonObject> BuildForItemPage(PageMetadata metadata, string description) =>
            [new JsonObject { ["@type"] = "WebPage" }];

        public IReadOnlyList<JsonObject> BuildProductNodes(PageMetadata metadata, ProductFacts facts) => BuildForVariantPage(metadata, facts);

        public IReadOnlyList<JsonObject> BuildForVariantPage(PageMetadata metadata, ProductFacts facts)
        {
            Facts = facts;
            var nodes = new List<JsonObject> { new() { ["@type"] = "WebPage" } };
            if (facts.LowestPrice is not null)
            {
                nodes.Add(new JsonObject { ["@type"] = "Product" });
            }

            return nodes;
        }
    }
}

/// <summary>Every picture is neutral.</summary>
internal sealed class FakeItemPictureColour : VirtualEconomyIndex.Web.Features.Images.IItemPictureColour
{
    public int? GetHueStep(string? imageSourceUrl) => null;

    public bool HasClearColour(string? imageSourceUrl) => false;

    public bool IsFramed(string? imageSourceUrl) => false;

    public int? GetHueStep(string? imageSourceUrl, string gameSlug) => null;
}
