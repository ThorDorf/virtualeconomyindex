using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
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
        TradeUpPaths = TradeUpPathBuilder.Build(page.Tiers);
        if (toolCatalogue.Find(page.Game.Slug, options.Value.TradeUpToolSlug) is { } tool)
        {
            TradeUpCalculatorPath = "/" + page.Game.Slug + "/tools/" + tool.ToolSlug + "/";
        }

        SummarySentences = BuildSummary(page, prices);
        SiblingCollections = await BuildSiblingCollectionsAsync(page, path, cancellationToken);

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

        // Every item shown is handed over; the builder describes at most as many rows as the playbook allows (section 5.1).
        var entries = items
            .Take(options.Value.MaximumStructuredDataItems)
            .Select(item => new ItemListEntry(item.Name, ItemPath(page.Game.Slug, item.Slug)))
            .ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, name, page.ItemCount, entries))
        {
            Metadata.StructuredData.Add(node);
        }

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
    private async Task<LinkModule?> BuildSiblingCollectionsAsync(CollectionPageReadModel page, string path, CancellationToken cancellationToken)
    {
        var list = await collectionListQuery.GetAsync(page.Game.Slug, cancellationToken);
        if (list is null)
        {
            return null;
        }

        var releasedOn = page.Collection.ReleasedOn?.DayNumber;
        var candidates = list.Collections
            .Where(collection => collection.CollectionIdentifier != page.Collection.Identifier && collection.TotalValue is not null)
            .OrderBy(collection => releasedOn is { } day && collection.ReleasedOn is { } other ? Math.Abs(other.DayNumber - day) : int.MaxValue)
            .ThenBy(collection => collection.Name, StringComparer.Ordinal)
            .Select(collection => new LinkCandidate(collection.Name, CollectionPath(page.Game.Slug, collection.Slug), IndexState.NoIndex));
        return linkModuleBuilder.Build(WebPageTypes.Collection, LinkModuleName, path, candidates);
    }
}
