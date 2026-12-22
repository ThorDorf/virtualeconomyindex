using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>
/// The list of a category or of one weapon (task WEB-019; product specification section 3.3): filters, orders and pages are
/// GET requests rendered on the server.
/// </summary>
public abstract class ItemListPageModelBase(ItemListPageServices services) : PublicPageModel
{
    public ItemListBodyModel Body { get; private set; } = null!;

    protected async Task<IActionResult> HandleAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        var options = services.Options.Value;
        var text = services.Text;
        var request = ItemListRequest.Parse(Request.Query, categoryPath, services.Filters);
        if (request is null)
        {
            return NotFound();
        }

        var offset = (long)(request.PageNumber - 1) * options.PageSize;
        if (offset > int.MaxValue - options.ReadBlockSize)
        {
            return NotFound();
        }

        var block = new PagedRequest((int)(offset / options.ReadBlockSize) + 1, options.ReadBlockSize);
        var list = await services.Query.GetAsync(gameSlug, categoryPath, request.Filter, request.Sort.Order, block, cancellationToken);
        if (list?.Category is null
            || PaginationWindow.Create(request.PageNumber, list.TotalCount, options.PageSize) is not { } window
            || (request.IsFiltered && list.TotalCount == 0))
        {
            return NotFound();
        }

        var barePath = "/" + list.Game.Slug + "/" + list.Category.Path + "/";
        var indexState = await services.IndexStates.ResolveAsync(barePath, cancellationToken);
        if (indexState == IndexState.Hidden)
        {
            return NotFound();
        }

        var rows = list.Items.Skip((int)(offset % options.ReadBlockSize)).Take(options.PageSize).ToList();

        // The price figures are told only when the read above holds every item of the list.
        var facts = list.TotalCount <= options.ReadBlockSize && block.PageNumber == 1
            ? ItemListFacts.From(list.Category.Name, list.Items)
            : null;
        var lowest = facts?.CheapestItemPrice is { } cheapest ? services.Formatter.FormatPrice(cheapest) : null;
        var highest = facts?.DearestItemPrice is { } dearest ? services.Formatter.FormatPrice(dearest) : null;
        var count = services.Formatter.FormatCount(list.TotalCount, CountContext.Table);

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["weapon"] = list.Category.Name,
            ["count"] = list.TotalCount.ToString(CultureInfo.InvariantCulture),
            ["gameTag"] = list.Game.ShortName,
        };
        var isInGameCurrency = !services.Formatter.PricesAreConvertible;
        var pattern = isInGameCurrency ? PagePatternType.ItemListInGameCurrency : PagePatternType.ItemList;
        var textSuffix = isInGameCurrency ? ItemListText.InGameCurrencySuffix : string.Empty;
        var heading = services.Patterns.BuildHeading(pattern, values);
        var introduction = lowest is not null && highest is not null
            ? text["IntroductionWithRange" + textSuffix, count, list.Category.Name, lowest, highest].Value
            : text["Introduction" + textSuffix, count, list.Category.Name].Value;
        DateTime? dataUpdated = list.Items.Max(item => item.ReferencePrice?.ObservedAtUtc);

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(list.Game.Slug, list.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(list.Game.Identifier));
        Metadata.Title = services.Patterns.BuildTitle(pattern, values, request.PageNumber);
        if (!request.IsFiltered && lowest is not null && highest is not null)
        {
            values["low"] = lowest;
            values["high"] = highest;
            Metadata.Description = services.Patterns.BuildDescription(pattern, values);
        }

        Metadata.CanonicalPath = services.CanonicalPaths.Build(barePath, Request.Query);
        Metadata.IndexState = indexState;
        Metadata.ContentModifiedAtUtc = dataUpdated;
        Metadata.Breadcrumb = BuildBreadcrumb(list);
        var firstPosition = ((request.PageNumber - 1) * options.PageSize) + 1;
        var entries = rows.Select(row => new ItemListEntry(row.Name, ItemPath(list.Game.Slug, row.Slug))).ToList();
        foreach (var node in services.StructuredData.Build(Metadata, heading, list.TotalCount, entries, firstPosition))
        {
            Metadata.StructuredData.Add(node);
        }


        // The sentences of the summary are written in United States dollars.
        var summary = facts is null || request.IsFiltered || isInGameCurrency
            ? []
            : services.Summaries.Build(ItemListFacts.StableIdentifier(barePath), facts, minimumSentences: 2, maximumSentences: 4).Sentences;
        var parentListPath = (list.Breadcrumb.Count > 1 ? list.Breadcrumb[^2].Path : null) ?? "/" + list.Game.Slug + "/";

        Body = new ItemListBodyModel(
            request,
            barePath,
            Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList(),
            heading,
            introduction,
            dataUpdated,
            rows,
            BuildColumns(isInGameCurrency),
            new PaginationModel(window.CurrentPage, window.TotalPages, request.BuildUrl(barePath, request.Sort), options.PageSize),
            summary,
            await services.Links.BuildRelatedGroupsAsync(list, barePath, cancellationToken),
            services.Links.BuildTools(list.Game.Slug, barePath),
            parentListPath);

        return Page();
    }

    /// <summary>The path of an item page (decision URL-2).</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    private List<BreadcrumbEntry> BuildBreadcrumb(ItemListReadModel list)
    {
        var trail = new List<BreadcrumbEntry> { new(services.Text["BreadcrumbHome"].Value, "/") };
        trail.AddRange(list.Breadcrumb.Select((entry, index) =>
            new BreadcrumbEntry(entry.Name, index == list.Breadcrumb.Count - 1 ? null : entry.Path)));
        return trail;
    }

    private List<ColumnDefinition> BuildColumns(bool isInGameCurrency)
    {
        var text = services.Text;
        List<ColumnDefinition> columns =
        [
            new("name", text["ColumnName"].Value),
            new("rarity", text["ColumnRarity"].Value, Priority: 2),
            new("price", text["ColumnPrice"].Value, Numeric: true),
            new("change-24-hours", text["ColumnChange24Hours"].Value, Numeric: true, Priority: 2),
            new("change-7-days", text["ColumnChange7Days"].Value, Numeric: true, Priority: 2),
            new("change-30-days", text["ColumnChange30Days"].Value, Numeric: true),
            new("listings", text["ColumnListings"].Value, Numeric: true, Priority: 3),
            new("trend", text["ColumnTrend"].Value, Priority: 3),
        ];

        // The exchange inside a game counts no listings, and its items have no rarity.
        return isInGameCurrency ? columns.Where(column => column.Key is not ("rarity" or "listings")).ToList() : columns;
    }
}
