using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>
/// <c>/search/?q=</c> (task WEB-043; product specification section 3.20). The best result is shown large, the others as
/// pictures beside it. Before a search, and where nothing is found, a famous item of each game stands there.
/// Never cached and never indexed.
/// </summary>
[EnableRateLimiting(RateLimitingPolicyNames.Search)]
public sealed class SearchModel(
    IItemImageUrlProvider imageUrls,
    ISearchQuery searchQuery,
    ISearchNeighbourQuery neighbourQuery,
    IGameListQuery gameListQuery,
    IGameShowpieceQuery showpieceQuery,
    IItemPictureColour pictureColour,
    TimeProvider timeProvider,
    IStringLocalizer<SearchModel> text,
    IOptions<SearchPageOptions> options) : PublicPageModel
{
    public const string SearchPath = "/search/";
    public const int MinimumQueryLength = 2;
    public const int MaximumQueryLength = 80;

    private const string TitleBar = " | ";
    private const string KnifeMark = "\u2605 ";
    private const string DollarCode = "USD";

    private Dictionary<string, GameListEntryReadModel> games = [];

    /// <summary>What the search field is filled with.</summary>
    public string SearchText { get; private set; } = string.Empty;

    /// <summary>What nothing was found for, or null.</summary>
    public string? MissingText { get; private set; }

    public SearchTile? Best { get; private set; }

    public IReadOnlyList<SearchTile> Tiles { get; private set; } = [];

    /// <summary>The heading over <see cref="Neighbours"/>.</summary>
    public string? NeighbourHeading { get; private set; }

    public IReadOnlyList<SearchTile> Neighbours { get; private set; } = [];

    public IReadOnlyList<SearchTextLink> TextLinks { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string? q, string? game, CancellationToken cancellationToken)
    {
        SearchText = q?.Trim() ?? string.Empty;
        var query = SearchText.Length is >= MinimumQueryLength and <= MaximumQueryLength ? SearchText : string.Empty;

        this.SetPageType(WebPageTypes.SearchResults);
        Metadata.Title = query.Length == 0 ? text["Title"].Value : text["TitleWithQuery", query].Value;
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = SearchPath;
        Metadata.RobotsDirectiveOverride = "noindex, nofollow";

        games = (await gameListQuery.GetAsync(cancellationToken)).Games.ToDictionary(entry => entry.Slug, StringComparer.Ordinal);
        if (GameOf(game) is { } searchedGame)
        {
            // A search from a page of a game stays in that game.
            ViewData[LayoutViewDataKeys.CurrentGameSlug] = searchedGame.Slug;
        }

        var results = query.Length == 0
            ? []
            : await searchQuery.GetOfGameFirstAsync(query, game, options.Value.MaximumResults, cancellationToken);
        if (results.Count == 0)
        {
            await ShowFamousItemsAsync(query, cancellationToken);
        }
        else
        {
            await ShowResultsAsync(results, cancellationToken);
        }

        return Page();
    }

    private static bool HasPicture(SearchResultReadModel result) =>
        result.DocumentType is SearchDocumentType.Item or SearchDocumentType.Container;

    private async Task ShowFamousItemsAsync(string query, CancellationToken cancellationToken)
    {
        var showpieces = (await showpieceQuery.GetAsync(cancellationToken))
            .Where(showpiece => showpiece.IsItemPageServed && showpiece.ImageSourceUrl is not null)
            .ToList();
        if (query.Length > 0)
        {
            MissingText = query;
        }
        else if (showpieces.Count > 0)
        {
            // Another game every day. A small picture would be blurred at this size.
            var large = showpieces.Where(showpiece => !imageUrls.IsSmallPicture(showpiece.ImageSourceUrl)).ToList();
            var choice = large.Count > 0 ? large : showpieces;
            var today = choice[timeProvider.GetUtcNow().DayOfYear % choice.Count];
            Best = ToTile(today, true);
            showpieces.Remove(today);
        }

        Tiles = showpieces.Select(showpiece => ToTile(showpiece, false)).ToList();
    }

    private async Task ShowResultsAsync(IReadOnlyList<SearchResultReadModel> results, CancellationToken cancellationToken)
    {
        var first = results[0];
        TextLinks = results
            .Skip(1)
            .Where(result => !HasPicture(result))
            .Take(options.Value.MaximumTextLinks)
            .Select(result => new SearchTextLink(result.Title, text["Type" + TypeOf(result)].Value, result.UrlPath))
            .ToList();

        if (first.DocumentType is SearchDocumentType.Game or SearchDocumentType.ItemList)
        {
            // What the list holds says more than items that happen to have its name in theirs.
            var held = await neighbourQuery.GetAsync(first, options.Value.MaximumNeighbours, cancellationToken);
            Tiles = held.Items.Select(item => ToTile(item, first)).ToList();
            var famous = first.DocumentType is SearchDocumentType.Game
                ? (await showpieceQuery.GetAsync(cancellationToken)).FirstOrDefault(showpiece => showpiece.GameSlug == first.GameSlug)?.ImageSourceUrl
                : null;
            Best = ToPageTile(first, famous ?? (held.Items.Count > 0 ? held.Items[0].ImageSourceUrl : null));
            return;
        }

        Best = HasPicture(first) ? ToTile(first, true) : ToPageTile(first, null);
        Tiles = results.Skip(1).Where(HasPicture).Take(options.Value.MaximumTiles).Select(result => ToTile(result, false)).ToList();
        if (Tiles.Count < options.Value.NeighboursBelow)
        {
            var neighbours = await neighbourQuery.GetAsync(first, options.Value.MaximumNeighbours, cancellationToken);
            var shown = Tiles.Select(tile => tile.Url).ToHashSet(StringComparer.Ordinal);
            Neighbours = neighbours.Items.Where(item => !shown.Contains(item.UrlPath)).Select(item => ToTile(item, first)).ToList();
            NeighbourHeading = neighbours.CategoryName ?? GameOf(first.GameSlug)?.Name;
        }
    }

    /// <summary>A result that is not an item, with the picture of the best known item it holds.</summary>
    private SearchTile ToPageTile(SearchResultReadModel result, string? picture) => new(
        result.Title,
        text["Type" + TypeOf(result)].Value,
        result.UrlPath,
        picture,
        null,
        null,
        ItemTintColour.AttributeValue(pictureColour.GetHueStep(picture, result.GameSlug ?? string.Empty)));

    private SearchTile ToTile(SearchNeighbourReadModel item, SearchResultReadModel first) =>
        ToTile(item.Title, item.UrlPath, item.ImageSourceUrl, item.Price, item.NativeCurrencyCode, first.GameSlug, false);

    private SearchTile ToTile(SearchResultReadModel result, bool isBest) => ToTile(
        result.Title, result.UrlPath, result.ImageSourceUrl ?? result.ImageFileName, result.ReferencePrice?.Amount, result.ReferencePrice?.CurrencyCode, result.GameSlug, isBest);

    private SearchTile ToTile(GameShowpieceReadModel item, bool isBest) => ToTile(
        item.ItemName, $"/{item.GameSlug}/items/{item.ItemSlug}/", item.ImageSourceUrl, item.Price, item.CurrencyCode, item.GameSlug, isBest);

    /// <summary>"AK-47 | Redline" is "Redline" with "AK-47" below it; another item has its game there. The best result names both.</summary>
    private SearchTile ToTile(string name, string url, string? picture, decimal? price, string? currencyCode, string? gameSlug, bool isBest)
    {
        var plainName = name.Replace(KnifeMark, string.Empty, StringComparison.Ordinal);
        var bar = plainName.IndexOf(TitleBar, StringComparison.Ordinal);
        var kind = bar > 0 ? plainName[..bar] : null;
        var title = (bar > 0 ? plainName[(bar + TitleBar.Length)..] : plainName).Replace(TitleBar, ", ", StringComparison.Ordinal);
        var game = GameOf(gameSlug);
        return new SearchTile(
            title,
            isBest ? string.Join(", ", new[] { kind, game?.Name }.Where(part => part is not null)) : kind ?? game?.ShortName,
            url,
            picture,
            price,
            currencyCode == DollarCode ? null : currencyCode,
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(picture, gameSlug ?? string.Empty)));
    }

    private GameListEntryReadModel? GameOf(string? slug) => slug is null ? null : games.GetValueOrDefault(slug);

    /// <summary>The end of the key of the type's name.</summary>
    private static string TypeOf(SearchResultReadModel result) => result.DocumentType switch
    {
        SearchDocumentType.Game => "Game",
        SearchDocumentType.ItemList => "List",
        SearchDocumentType.Collection => "Collection",
        SearchDocumentType.Marketplace => "Marketplace",
        SearchDocumentType.Index => "Index",
        // Glossary terms and marketplace reviews are content files too; their path says what they are.
        SearchDocumentType.Content when result.UrlPath.StartsWith("/glossary/", StringComparison.Ordinal) => "Glossary",
        SearchDocumentType.Content when result.UrlPath.StartsWith("/marketplaces/", StringComparison.Ordinal) => "Marketplace",
        _ => "Article",
    };
}
