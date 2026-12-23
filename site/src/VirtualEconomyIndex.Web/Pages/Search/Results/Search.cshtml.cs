using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.SearchResults;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>
/// <c>/search/?q=</c> (task WEB-043; product specification section 3.20). One search query per request; the tabs and
/// pages are cut from its results. Never cached and never indexed.
/// </summary>
[EnableRateLimiting(RateLimitingPolicyNames.Search)]
public sealed class SearchModel(
    ISearchQuery searchQuery,
    IStringLocalizer<SearchModel> text,
    IOptions<SearchPageOptions> options,
    IDisplayFormatter formatter) : PublicPageModel
{
    public const string SearchPath = "/search/";

    private const int MinimumQueryLength = 2;
    private const int MaximumQueryLength = 80;
    private const string AllType = "all";
    private const string DollarCode = "USD";

    /// <summary>The <c>type</c> values in tab order, with the key of their tab label and of their row label.</summary>
    private static readonly (string Type, string LabelKey, string RowKey)[] Types =
    [
        ("games", "TabGames", "TypeGame"),
        ("lists", "TabLists", "TypeList"),
        ("items", "TabItems", "TypeItem"),
        ("cases", "TabCases", "TypeCase"),
        ("collections", "TabCollections", "TypeCollection"),
        ("marketplaces", "TabMarketplaces", "TypeMarketplace"),
        ("articles", "TabArticles", "TypeArticle"),
        ("glossary", "TabGlossary", "TypeGlossary"),
    ];

    /// <summary>The trimmed query, empty when the visitor has not searched for anything usable yet.</summary>
    public string Query { get; private set; } = string.Empty;

    /// <summary>What the search box is filled with.</summary>
    public string SearchText { get; private set; } = string.Empty;

    public IReadOnlyList<SearchResultGroup> Groups { get; private set; } = [];

    public IReadOnlyList<SearchResultRow> Rows { get; private set; } = [];

    public string? CurrentType { get; private set; }

    public PaginationModel? Pagination { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? q, string? type, CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber)
            || (type is not null && !Types.Any(candidate => candidate.Type == type)))
        {
            return NotFound();
        }

        SearchText = q?.Trim() ?? string.Empty;
        Query = SearchText.Length is >= MinimumQueryLength and <= MaximumQueryLength ? SearchText : string.Empty;
        CurrentType = type;

        this.SetPageType(WebPageTypes.SearchResults);
        Metadata.Title = Query.Length == 0 ? text["Title"].Value : text["TitleWithQuery", Query].Value;
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = SearchPath;
        Metadata.RobotsDirectiveOverride = "noindex, nofollow";

        if (Query.Length == 0)
        {
            return pageNumber == 1 ? Page() : NotFound();
        }

        var found = await searchQuery.GetAsync(Query, null, null, options.Value.MaximumResults, cancellationToken);
        var results = found.Results.Select(result => (Result: result, Type: TypeOf(result))).ToList();
        var shown = type is null ? results : results.Where(entry => entry.Type == type).ToList();

        // Decision URL-4: a filter or a page with nothing on it is not found. A search without results is a normal page.
        var window = PaginationWindow.Create(pageNumber, shown.Count, options.Value.PageSize);
        if (window is null || (type is not null && shown.Count == 0))
        {
            return NotFound();
        }

        Groups = BuildGroups(results);
        Rows = shown
            .Skip((pageNumber - 1) * options.Value.PageSize)
            .Take(options.Value.PageSize)
            .Select(entry => ToRow(entry.Result, entry.Type))
            .ToList();
        Pagination = window.TotalPages > 1
            ? new PaginationModel(pageNumber, window.TotalPages, SearchUrl(Query, type), options.Value.PageSize)
            : null;

        return Page();
    }

    private static string SearchUrl(string query, string? type) =>
        SearchPath + "?" + QueryStringWriter.Write([new("q", query), new("type", type)]);

    /// <summary>The <c>type</c> value of a result; null for an index, which only the "All" tab lists.</summary>
    private static string? TypeOf(SearchResultReadModel result) => result.DocumentType switch
    {
        SearchDocumentType.Game => "games",
        SearchDocumentType.ItemList => "lists",
        SearchDocumentType.Item => "items",
        SearchDocumentType.Container => "cases",
        SearchDocumentType.Collection => "collections",
        SearchDocumentType.Marketplace => "marketplaces",
        // Glossary terms and marketplace reviews are content files too; their path says which tab they belong to.
        SearchDocumentType.Content when result.UrlPath.StartsWith("/glossary/", StringComparison.Ordinal) => "glossary",
        SearchDocumentType.Content when result.UrlPath.StartsWith("/marketplaces/", StringComparison.Ordinal) => "marketplaces",
        SearchDocumentType.Content => "articles",
        _ => null,
    };

    private List<SearchResultGroup> BuildGroups(List<(SearchResultReadModel Result, string? Type)> results)
    {
        if (results.Count == 0)
        {
            return [];
        }

        var groups = new List<SearchResultGroup> { new(AllType, text["TabAll"].Value, results.Count, SearchUrl(Query, null)) };
        foreach (var (type, labelKey, _) in Types)
        {
            var count = results.Count(entry => entry.Type == type);
            if (count > 0)
            {
                groups.Add(new SearchResultGroup(type, text[labelKey].Value, count, SearchUrl(Query, type)));
            }
        }

        return groups;
    }

    private SearchResultRow ToRow(SearchResultReadModel result, string? type)
    {
        var typeLabel = text[type is null ? "TypeIndex" : Types.First(candidate => candidate.Type == type).RowKey].Value;
        var picture = result.ImageSourceUrl ?? result.ImageFileName;
        if (result.ReferencePrice is { CurrencyCode: not DollarCode } price)
        {
            // The cards print dollars. A price in the currency of a game stands beside the kind of result: "Item, 1,830 gp".
            return new SearchResultRow(result.Title, result.UrlPath, picture, typeLabel + ", " + formatter.FormatPrice(price.Amount, price.CurrencyCode), null, null);
        }

        return new SearchResultRow(
            result.Title,
            result.UrlPath,
            picture,
            typeLabel,
            result.ReferencePrice?.Amount,
            result.Change7DaysPercent,
            result.ReferencePrice is null ? null : new DateTimeOffset(result.ReferencePrice.ObservedAtUtc));
    }
}
