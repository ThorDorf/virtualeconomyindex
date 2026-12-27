using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>
/// The collection page <c>/{game}/collections/{collection}/</c> (task WEB-031; product specification section 3.7). The
/// sibling collections of the "Related groups" module come from <see cref="ICollectionListQuery"/>, because the
/// collection read model has none.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class CollectionModel(
    ICollectionPageQuery collectionPageQuery,
    ICollectionListQuery collectionListQuery,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDataSummaryBuilder<GroupSummaryFacts> dataSummaryBuilder,
    ILinkModuleBuilder linkModuleBuilder,
    IContainerListQuery containerListQuery,
    IItemPictureColour pictureColour,
    ToolCatalogue toolCatalogue,
    IDisplayFormatter formatter,
    IStringLocalizer<CollectionModel> text,
    IOptions<CollectionPageOptions> options) : PublicPageModel
{
    private const string LinkModuleName = "SiblingCollections";

    /// <summary>The read model; set when the page is served.</summary>
    public CollectionPageReadModel Read { get; private set; } = null!;

    public string Heading { get; private set; } = string.Empty;

    /// <summary>The newest observation of a price on the page; null when no item is priced.</summary>
    public DateTime? DataUpdatedAtUtc { get; private set; }

    /// <summary>The number of items with a price.</summary>
    public int PricedItemCount { get; private set; }

    public IReadOnlyList<TradeUpPath> TradeUpPaths { get; private set; } = [];

    /// <summary>The path of the trade-up calculator, or null when the tool catalogue has none.</summary>
    public string? TradeUpCalculatorPath { get; private set; }

    /// <summary>The sentences of the group summary; empty when there are fewer than the minimum.</summary>
    public IReadOnlyList<string> SummarySentences { get; private set; } = [];

    public LinkModule? SiblingCollections { get; private set; }

    /// <summary>The opening of the page: the dearest item, the cost of one of each and the price range.</summary>
    public StageContent Stage { get; private set; } = null!;

    /// <summary>The items as cards, the rarest first and within a rarity the dearest first.</summary>
    public IReadOnlyList<ContentsTier> Tiers { get; private set; } = [];

    /// <summary>The cases that hold an item of the collection, as cards.</summary>
    public IReadOnlyList<ItemGridEntry> CaseCards { get; private set; } = [];

    /// <summary><see cref="SiblingCollections"/> as cards.</summary>
    public IReadOnlyList<ItemGridEntry> SiblingCards { get; private set; } = [];

    public string ReferencePriceMethodologyPath => options.Value.ReferencePriceMethodologyPath;

    public string PriceChangeMethodologyPath => options.Value.PriceChangeMethodologyPath;

    /// <summary>The path of the collection list of the game, which the empty state links to.</summary>
    public string CollectionListPath => "/" + Read.Game.Slug + "/collections/";

    public async Task<IActionResult> OnGetAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken)
    {
        var page = await collectionPageQuery.GetAsync(gameSlug, collectionSlug, cancellationToken);
        if (page is null || page.IndexState == IndexState.Hidden)
        {
            return NotFound();
        }

        Read = page;
        var name = page.Collection.Name;
        var path = CollectionPath(page.Game.Slug, page.Collection.Slug);
        var items = page.Tiers.SelectMany(tier => tier.Items).ToList();
        var prices = items
            .Where(item => item.ReferencePrice is not null)
            .Select(item => item.ReferencePrice!)
            .ToList();
        PricedItemCount = prices.Count;
        DataUpdatedAtUtc = prices.Count == 0 ? null : prices.Max(price => price.ObservedAtUtc);
        TradeUpPaths = TradeUpPathBuilder.Build([.. page.Tiers.Where(tier => !options.Value.RaritiesWithoutTradeUp.Contains(tier.RarityKey))]);
        if (toolCatalogue.Find(page.Game.Slug, options.Value.TradeUpToolSlug) is { } tool)
        {
            TradeUpCalculatorPath = "/" + page.Game.Slug + "/tools/" + tool.ToolSlug + "/";
        }

        SummarySentences = BuildSummary(page, prices);
        Tiers = page.Tiers.Where(tier => tier.Items.Count > 0).Select(tier => ToTier(page.Game.Slug, tier)).ToList();
        CaseCards = await BuildCaseCardsAsync(page, cancellationToken);
        await BuildSiblingCollectionsAsync(page, path, cancellationToken);

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["collection"] = name,
            ["gameTag"] = page.Game.ShortName,
            ["count"] = page.ItemCount.ToString(CultureInfo.InvariantCulture),
            ["low"] = formatter.FormatPrice(page.CheapestItem?.Price.Amount),
            ["high"] = formatter.FormatPrice(page.MostExpensiveItem?.Price.Amount),
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Collection, values);

        this.SetPageType(WebPageTypes.Collection);
        this.SetGame(page.Game.Slug, page.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(page.Game.Identifier));
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Collection, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.Collection, values);
        Metadata.CanonicalPath = path;
        Metadata.IndexState = page.IndexState;
        Metadata.ContentModifiedAtUtc = DataUpdatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(page.Game.Name, "/" + page.Game.Slug + "/"),
            new BreadcrumbEntry(text["BreadcrumbCollections"].Value, CollectionListPath),
            new BreadcrumbEntry(name, null),
        ];

        Stage = BuildStage(page, items);

        // Every item shown is handed over; the builder describes at most as many rows as the playbook allows (section 5.1).
        var entries = items
            .Take(options.Value.MaximumStructuredDataItems)
            .Select(item => new ItemListEntry(item.Name, ItemPath(page.Game.Slug, item.Slug)))
            .ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, name, page.ItemCount, entries))
        {
            Metadata.StructuredData.Add(node);
        }

        Metadata.OpenGraph.Card = new PageShareCard(Heading, items.OrderByDescending(item => item.ReferencePrice?.Amount).Select(item => formatter.Priced(item.ImageSourceUrl, item.ReferencePrice?.Amount)));
        return Page();
    }

    public static string CollectionPath(string gameSlug, string collectionSlug) => "/" + gameSlug + "/collections/" + collectionSlug + "/";

    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    public static string CasePath(string gameSlug, string containerSlug) => "/" + gameSlug + "/cases/" + containerSlug + "/";

    private IReadOnlyList<string> BuildSummary(CollectionPageReadModel page, List<PriceReadModel> prices)
    {
        var amounts = prices.Select(price => price.Amount).Order().ToList();
        decimal? median = amounts.Count == 0
            ? null
            : (amounts[(amounts.Count - 1) / 2] + amounts[amounts.Count / 2]) / 2m;

        // The read model has no 30-day change of the median price, so the trend families do not apply.
        var facts = new GroupSummaryFacts(
            page.Collection.Name,
            amounts.Count,
            median,
            page.CheapestItem?.Name,
            page.CheapestItem?.Price.Amount,
            page.MostExpensiveItem?.Name,
            page.MostExpensiveItem?.Price.Amount);
        var summary = dataSummaryBuilder.Build(
            page.Collection.Identifier,
            facts,
            options.Value.MinimumSummarySentences,
            options.Value.MaximumSummarySentences);
        return summary.MeetsMinimum ? summary.Sentences : [];
    }

    /// <summary>
    /// The other collections of the game with at least one priced item (a page with data is served, decision SEO-2),
    /// nearest release date first. The link module cuts the list to its configured maximum.
    /// </summary>
    private async Task BuildSiblingCollectionsAsync(CollectionPageReadModel page, string path, CancellationToken cancellationToken)
    {
        var list = await collectionListQuery.GetAsync(page.Game.Slug, cancellationToken);
        if (list is null)
        {
            return;
        }

        var releasedOn = page.Collection.ReleasedOn?.DayNumber;
        var siblings = list.Collections
            .Where(collection => collection.CollectionIdentifier != page.Collection.Identifier && collection.TotalValue is not null)
            .OrderBy(collection => releasedOn is { } day && collection.ReleasedOn is { } other ? Math.Abs(other.DayNumber - day) : int.MaxValue)
            .ThenBy(collection => collection.Name, StringComparer.Ordinal)
            .ToList();
        SiblingCollections = linkModuleBuilder.Build(
            WebPageTypes.Collection,
            LinkModuleName,
            path,
            siblings.Select(collection => new LinkCandidate(collection.Name, CollectionPath(page.Game.Slug, collection.Slug), IndexState.NoIndex)));
        SiblingCards = (SiblingCollections?.Entries ?? [])
            .Select(entry => (Entry: entry, Collection: siblings.First(collection => CollectionPath(page.Game.Slug, collection.Slug) == entry.Path)))
            .Select(pair => new ItemGridEntry(
                pair.Entry.Text,
                pair.Entry.Path,
                pair.Collection.DearestItemImageSourceUrl ?? pair.Collection.ImageSourceUrl,
                pair.Collection.TotalValue,
                Note: text["SiblingNote", pair.Collection.ItemCount].Value))
            .ToList();
    }

    private StageContent BuildStage(CollectionPageReadModel page, List<CollectionPageItemReadModel> items)
    {
        var dearest = page.MostExpensiveItem is { } most ? items.FirstOrDefault(item => item.Slug == most.Slug) : null;
        var lead = new[]
        {
            page is { ItemCount: 1, CheapestItem: { } only }
                ? text["LeadOne", formatter.FormatPrice(only.Price.Amount)].Value
                : page is { CheapestItem: { } low, MostExpensiveItem: { } high }
                ? text["LeadRange", page.ItemCount, formatter.FormatPrice(low.Price.Amount), formatter.FormatPrice(high.Price.Amount)].Value
                : text["LeadCount", page.ItemCount].Value,
            page.Collection.ReleasedOn is { } releasedOn
                ? text["LeadReleased", formatter.FormatDate(new DateTimeOffset(releasedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)))].Value
                : null,
        };

        return new StageContent(
            Name: Heading,
            Lead: string.Join(' ', lead.OfType<string>()),
            ImageKey: dearest?.ImageSourceUrl,
            ImageAlternativeText: dearest?.Name ?? string.Empty,
            Tint: pictureColour.GetHueStep(dearest?.ImageSourceUrl),
            Number: page.TotalValue is null ? null : formatter.FormatPrice(page.TotalValue),
            Note: page.TotalValue is null
                ? null
                : PricedItemCount < page.ItemCount
                    ? text["TotalValueOfPriced", PricedItemCount, page.ItemCount].Value
                    : text["TotalValue"].Value,
            UpdatedAt: DataUpdatedAtUtc is { } updatedAt ? new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)) : null,
            ActionText: TradeUpCalculatorPath is null ? null : text["OpenTradeUpCalculator"].Value,
            ActionUrl: TradeUpCalculatorPath,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
    }

    private ContentsTier ToTier(string gameSlug, CollectionPageTierReadModel tier)
    {
        var grade = ItemPageBodyBuilder.ParseRarity(tier.RarityName);
        var cards = tier.Items
            .OrderByDescending(item => item.ReferencePrice?.Amount ?? -1m)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => new ItemGridEntry(
                item.Name,

                // An item without a price has no page (state Hidden), so it gets no link.
                item.ReferencePrice is null ? null : ItemPath(gameSlug, item.Slug),
                item.ImageSourceUrl,
                item.ReferencePrice?.Amount,
                item.ChangePercent30Days,
                text["Window30Days"].Value,
                grade,
                Note: FloatRange(item.AttributesJson)))
            .ToList();
        return new ContentsTier(
            tier.RarityName,
            ChanceText: null,
            cards.Take(options.Value.ItemsShownPerRarity).ToList(),
            cards.Skip(options.Value.ItemsShownPerRarity).ToList());
    }

    private string? FloatRange(string? attributesJson)
    {
        CounterStrike2ItemAttributes? attributes = null;
        try
        {
            attributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(attributesJson);
        }
        catch (System.Text.Json.JsonException)
        {
            // Attributes of another shape have no float range.
        }

        return attributes is { MinimumFloat: { } minimum, MaximumFloat: { } maximum }
            ? text["FloatRange", formatter.FormatFloatValue(minimum), formatter.FormatFloatValue(maximum)].Value
            : null;
    }

    /// <summary>The picture and price of a case come from the case list, because the collection read model has only its name.</summary>
    private async Task<IReadOnlyList<ItemGridEntry>> BuildCaseCardsAsync(CollectionPageReadModel page, CancellationToken cancellationToken)
    {
        if (page.Containers.Count == 0)
        {
            return [];
        }

        var list = await containerListQuery.GetAsync(
            page.Game.Slug,
            ContainerType.Case,
            ContainerListSort.ReleasedOnDescending,
            new PagedRequest(1, options.Value.CaseCandidates),
            cancellationToken);
        var cases = (list?.Containers ?? []).ToDictionary(container => container.Slug, StringComparer.Ordinal);
        return page.Containers
            .Select(container => (Container: container, Listed: cases.GetValueOrDefault(container.Slug)))

            // Only a name on an empty box says nothing.
            .Where(pair => pair.Listed is { } listed && (listed.ReferencePrice is not null || listed.ImageSourceUrl is not null))
            .Select(pair => new ItemGridEntry(
                pair.Container.Name,

                // A case without a price has no page yet, so it gets no link.
                pair.Listed?.ReferencePrice is null ? null : CasePath(page.Game.Slug, pair.Container.Slug),
                pair.Listed?.ImageSourceUrl,
                pair.Listed?.ReferencePrice?.Amount,
                pair.Listed?.ChangePercent7Days,
                Note: pair.Listed?.ExpectedValue is { } value ? text["CaseNote", formatter.FormatPrice(value)].Value : null))
            .ToList();
    }
}
