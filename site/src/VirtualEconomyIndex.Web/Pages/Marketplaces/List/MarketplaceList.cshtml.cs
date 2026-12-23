using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ShareBars;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.List;

/// <summary>One marketplace of the list. <paramref name="ProfilePath"/> is <c>null</c> while the profile page is not served.</summary>
public sealed record MarketplaceListRow(MarketplaceListEntryReadModel Marketplace, string? ProfilePath);

/// <summary>A game sold on several marketplaces: the one with the most lowest prices on a stage, and all of them as bars.</summary>
public sealed record MarketplaceListGame(string Slug, StageContent Stage, IReadOnlyList<ShareBar> Bars);

/// <summary>One link to the comparison of two marketplaces, drawn as its two halves.</summary>
public sealed record MarketplaceListComparison(MarketplaceListComparisonHalf First, MarketplaceListComparisonHalf Second, string Path);

/// <summary>One marketplace of a pair, with its colour and the share of items that are cheapest there.</summary>
public sealed record MarketplaceListComparisonHalf(string Name, int? Tint, string ShareText);

/// <summary>
/// The marketplace list <c>/marketplaces/</c> (task WEB-035): where the items of every released game are traded, which
/// marketplace has the lowest prices of each game with several, and the fees for the first game. The order never depends on affiliate status (decision MON-5):
/// the page does not read it.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Marketplace)]
public sealed class MarketplaceListModel(
    IMarketplaceListQuery marketplaceListQuery,
    IGameMarketplacesQuery gameMarketplacesQuery,
    IGameShowpieceQuery gameShowpieceQuery,
    IGameListQuery gameListQuery,
    IItemPictureColour pictureColour,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IOptions<MarketplaceProfileOptions> profileOptions,
    IStringLocalizer<MarketplaceListModel> text) : PublicPageModel
{
    private const decimal Hundred = 100m;

    /// <summary>The blue of the name mark; every game below has the colour of its own marketplace or item.</summary>
    private const int StageTint = 8;

    /// <summary>The headers of the table are the links, so no choice needs a text of its own.</summary>
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("cheapest", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("cheapest", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("name", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("name", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("seller-fee", DataTableUrlBuilder.AscendingValue, string.Empty),
        new("seller-fee", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("items", DataTableUrlBuilder.DescendingValue, string.Empty),
        new("items", DataTableUrlBuilder.AscendingValue, string.Empty),
    ];

    public IReadOnlyList<MarketplaceListRow> Rows { get; private set; } = [];

    public ListSort Sort { get; private set; } = null!;

    public StageContent Stage { get; private set; } = null!;

    /// <summary>One tile per game, with an item of the game and the place it is traded; empty while there is only one game.</summary>
    public IReadOnlyList<ItemGraphTileContent> GameTiles { get; private set; } = [];

    /// <summary>The games with several marketplaces, in the order of the game list; empty before the first prices.</summary>
    public IReadOnlyList<MarketplaceListGame> ComparedGames { get; private set; } = [];

    /// <summary>The name of the first game, whose marketplaces the table compares.</summary>
    public string MainGameName { get; private set; } = string.Empty;

    /// <summary>The pairs with the most prices, as links to their comparison.</summary>
    public IReadOnlyList<MarketplaceListComparison> Comparisons { get; private set; } = [];

    public SortState TableSort => new(
        Sort.Current.Sort,
        Sort.Current.Direction == DataTableUrlBuilder.DescendingValue ? SortDirection.Descending : SortDirection.Ascending);

    public string BarePath => MarketplaceProfileModel.MarketplaceListPath;

    public string Heading { get; private set; } = string.Empty;

    public string FeeMethodologyPath => profileOptions.Value.FeeMethodologyPath;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (ListSort.Parse(Request.Query, Choices) is not { } sort)
        {
            return NotFound();
        }

        var games = await gameMarketplacesQuery.GetAsync(cancellationToken);
        var mainGame = (await gameListQuery.GetAsync(cancellationToken)).Games is [var first, ..] ? first : null;
        MainGameName = mainGame?.Name ?? string.Empty;
        var read = SelectMarketplaces(await marketplaceListQuery.GetAsync(cancellationToken), games, mainGame?.Slug);
        Sort = sort;

        // The read model is ordered by name, and these orders are stable.
        // An unknown fee comes last in both directions.
        var isDescending = sort.Current.Direction == DataTableUrlBuilder.DescendingValue;
        var knownFeesFirst = read.Marketplaces.OrderBy(entry => !entry.Fees.IsConfirmed || entry.Fees.Schedule.SellerFeePercent is null);
        IEnumerable<MarketplaceListEntryReadModel> ordered = (sort.Current.Sort, isDescending) switch
        {
            ("seller-fee", false) => knownFeesFirst.ThenBy(entry => entry.Fees.Schedule.SellerFeePercent),
            ("seller-fee", true) => knownFeesFirst.ThenByDescending(entry => entry.Fees.Schedule.SellerFeePercent),
            ("items", false) => read.Marketplaces.OrderBy(entry => entry.ItemCoverage),
            ("items", true) => read.Marketplaces.OrderByDescending(entry => entry.ItemCoverage),
            ("cheapest", false) => read.Marketplaces.OrderBy(entry => entry.CheapestShare),
            ("cheapest", true) => read.Marketplaces.OrderByDescending(entry => entry.CheapestShare),
            (_, true) => read.Marketplaces.Reverse(),
            _ => read.Marketplaces,
        };

        var rows = new List<MarketplaceListRow>();
        foreach (var entry in ordered)
        {
            var path = MarketplaceProfileModel.MarketplaceListPath + entry.Slug + "/";
            var state = await indexStates.ResolveAsync(path, cancellationToken);
            rows.Add(new MarketplaceListRow(entry, state == IndexState.Hidden ? null : path));
        }

        Rows = rows;
        Heading = text["Heading"].Value;

        this.SetPageType(WebPageTypes.MarketplaceList);
        Metadata.CacheTags.Add(CacheTags.PricesAll);
        var places = games.SelectMany(game => game.Marketplaces).DistinctBy(place => place.MarketplaceIdentifier).ToList();
        foreach (var identifier in read.Marketplaces.Select(entry => entry.MarketplaceIdentifier).Union(places.Select(place => place.MarketplaceIdentifier)))
        {
            Metadata.CacheTags.Add(CacheTags.Marketplace(identifier));
        }

        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = BarePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = read.Marketplaces.Select(entry => entry.LastSeenAtUtc).Concat(places.Select(place => (DateTime?)place.LastSeenAtUtc)).Max();
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbMarketplaces"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        ComparedGames = await BuildComparedGamesAsync(games, cancellationToken);
        GameTiles = await BuildGameTilesAsync(games, cancellationToken);
        BuildStage(games, places.Count);
        Comparisons = await BuildComparisonsAsync(rows, cancellationToken);

        return Page();
    }

    /// <summary>
    /// The marketplaces of the table: those with prices of the first game, with their number. Before its first prices every
    /// marketplace stays, except one that is known to sell only other games.
    /// </summary>
    private static MarketplaceListReadModel SelectMarketplaces(MarketplaceListReadModel read, IReadOnlyList<GameMarketplacesReadModel> games, string? mainGameSlug)
    {
        var counts = games.Where(game => game.GameSlug == mainGameSlug).SelectMany(game => game.Marketplaces).ToDictionary(place => place.MarketplaceIdentifier, place => place.PriceCount);
        var others = games.Where(game => game.GameSlug != mainGameSlug).SelectMany(game => game.Marketplaces).Select(place => place.MarketplaceIdentifier).ToHashSet();
        return new MarketplaceListReadModel([.. read.Marketplaces
            .Where(entry => counts.ContainsKey(entry.MarketplaceIdentifier) || (counts.Count == 0 && !others.Contains(entry.MarketplaceIdentifier)))
            .Select(entry => counts.TryGetValue(entry.MarketplaceIdentifier, out var count) ? entry with { ItemCoverage = count } : entry)]);
    }

    private void BuildStage(IReadOnlyList<GameMarketplacesReadModel> games, int placeCount)
    {
        var priceCount = games.Sum(game => game.Marketplaces.Sum(place => (long)place.PriceCount));
        Stage = new StageContent(
            Heading,
            Tint: StageTint,
            Number: priceCount == 0 ? null : formatter.FormatCount(priceCount, CountContext.Table),
            Unit: priceCount == 0 ? null : text["StageUnit"].Value,
            Note: priceCount == 0 ? null : GameTiles.Count > 0 ? text["StageNote", placeCount, games.Count].Value : text["StageNoteOneGame", placeCount, games[0].GameName].Value,
            UpdatedAt: Metadata.ContentModifiedAtUtc is { } updatedAt ? new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)) : null,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
    }

    /// <summary>A game with several marketplaces leads to its bars on this page, one with a single exchange to its start page.</summary>
    private async Task<IReadOnlyList<ItemGraphTileContent>> BuildGameTilesAsync(IReadOnlyList<GameMarketplacesReadModel> games, CancellationToken cancellationToken)
    {
        if (games.Count < 2)
        {
            return [];
        }

        var pictures = (await gameShowpieceQuery.GetAsync(cancellationToken)).ToDictionary(showpiece => showpiece.GameSlug, showpiece => showpiece.ImageSourceUrl);
        var compared = ComparedGames.Select(game => game.Slug).ToHashSet();
        return [.. games.Select(game =>
        {
            var picture = pictures.GetValueOrDefault(game.GameSlug);
            return new ItemGraphTileContent(
                game.GameName,
                compared.Contains(game.GameSlug) ? "#" + game.GameSlug : $"/{game.GameSlug}/",
                picture,
                pictureColour.GetHueStep(picture, game.GameSlug))
            {
                Note = game.Marketplaces.Count == 1 ? game.Marketplaces[0].Name : text["TileMarketplaces", game.Marketplaces.Count].Value,
                ValueText = text["TilePrices", formatter.FormatCount(game.Marketplaces.Sum(place => place.PriceCount), CountContext.Table)].Value,
            };
        })];
    }

    private async Task<IReadOnlyList<MarketplaceListGame>> BuildComparedGamesAsync(IReadOnlyList<GameMarketplacesReadModel> games, CancellationToken cancellationToken)
    {
        var compared = new List<MarketplaceListGame>();
        foreach (var game in games)
        {
            var ranked = game.Marketplaces.OrderByDescending(place => place.CheapestShare).ThenBy(place => place.Name, StringComparer.Ordinal).ToList();
            if (ranked.Count < 2 || ranked[0].CheapestCount == 0)
            {
                continue;
            }

            var bars = new List<ShareBar>();
            foreach (var place in ranked)
            {
                var path = MarketplaceProfileModel.MarketplaceListPath + place.Slug + "/";
                bars.Add(new ShareBar(
                    place.Name,
                    place.CheapestShare * Hundred,
                    formatter.FormatSharePercent(place.CheapestShare * Hundred),
                    await indexStates.ResolveAsync(path, cancellationToken) == IndexState.Hidden ? null : path));
            }

            compared.Add(new MarketplaceListGame(
                game.GameSlug,
                new StageContent(
                    text["GameHeading", game.GameName].Value,
                    Tint: profileOptions.Value.StageHue(ranked[0].Slug),
                    Number: bars[0].ValueText,
                    Note: text["LeaderNote", ranked[0].Name].Value,
                    Identifier: game.GameSlug),
                bars));
        }

        return compared;
    }

    /// <summary>Pairs in the order of the smaller coverage of the two, so that the pairs with the most to compare come first.</summary>
    private async Task<IReadOnlyList<MarketplaceListComparison>> BuildComparisonsAsync(List<MarketplaceListRow> rows, CancellationToken cancellationToken)
    {
        var priced = rows.Where(row => row.Marketplace.ItemCoverage > 0)
            .Select(row => row.Marketplace)
            .OrderByDescending(marketplace => marketplace.ItemCoverage)
            .ThenBy(marketplace => marketplace.Slug, StringComparer.Ordinal)
            .ToList();
        var pairs = priced
            .SelectMany((second, index) => priced.Take(index).Select(first => (First: first, Second: second)))
            .Select(pair => string.CompareOrdinal(pair.First.Slug, pair.Second.Slug) < 0 ? pair : (First: pair.Second, Second: pair.First));

        var comparisons = new List<MarketplaceListComparison>();
        foreach (var (first, second) in pairs)
        {
            if (comparisons.Count == profileOptions.Value.ComparisonLinkCount)
            {
                break;
            }

            var path = MarketplaceComparisonModel.ComparisonPath(first.Slug, second.Slug);
            if (await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden)
            {
                comparisons.Add(new MarketplaceListComparison(HalfOf(first), HalfOf(second), path));
            }
        }

        return comparisons;

        MarketplaceListComparisonHalf HalfOf(MarketplaceListEntryReadModel marketplace) =>
            new(marketplace.Name, profileOptions.Value.StageHue(marketplace.Slug), formatter.FormatSharePercent(marketplace.CheapestShare * Hundred));
    }
}
