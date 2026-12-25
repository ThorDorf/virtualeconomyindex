using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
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

/// <summary>A game sold on several marketplaces, with the share of its items that are cheapest on each.</summary>
/// <param name="Slug">The slug of the game, which is the identifier of its card.</param>
/// <param name="Name">The name of the game.</param>
/// <param name="Icon">The game as an icon that leads to its part of the page.</param>
/// <param name="GapsPath">Its page of price gaps, or null while that is not served.</param>
/// <param name="Places">The marketplaces that are cheapest for some item, the most often cheapest first.</param>
public sealed record MarketplaceListGame(string Slug, string Name, GamesMenuGame Icon, string? GapsPath, IReadOnlyList<MarketplaceListPlace> Places);

/// <summary>One marketplace of a game.</summary>
/// <param name="Name">The name.</param>
/// <param name="ShareText">The share of items that are cheapest there, as printed.</param>
/// <param name="SharePercent">The same share, which is the length of its bar.</param>
/// <param name="Path">Its profile, or null while that is not served.</param>
public sealed record MarketplaceListPlace(string Name, string ShareText, decimal SharePercent, string? Path);

/// <summary>One link to the comparison of two marketplaces, drawn as its two halves.</summary>
public sealed record MarketplaceListComparison(MarketplaceListComparisonHalf First, MarketplaceListComparisonHalf Second, string Path);

/// <summary>One marketplace of a pair, with the share of items that are cheapest there, or null where it has none.</summary>
public sealed record MarketplaceListComparisonHalf(string Name, string? ShareText);

/// <summary>
/// The marketplace list <c>/marketplaces/</c> (task WEB-035): which marketplace has the lowest prices of each
/// released game with several, and the fees for the first game. The order never depends on affiliate status (decision MON-5):
/// the page does not read it.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Marketplace)]
public sealed class MarketplaceListModel(
    IMarketplaceListQuery marketplaceListQuery,
    IGameMarketplacesQuery gameMarketplacesQuery,
    MarketsReader marketsReader,
    GameFaces gameFaces,
    IGameListQuery gameListQuery,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOptions<MarketplaceProfileOptions> profileOptions,
    IStringLocalizer<MarketplaceListModel> text) : PublicPageModel
{
    private const decimal Hundred = 100m;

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

    /// <summary>Which items the shares count.</summary>
    public string SharesNote => text["SharesNote", marketsReader.SmallestPriceText].Value;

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
        if (mainGame is not null && await marketsReader.ReadCheapestSharesAsync(mainGame.Slug, cancellationToken) is { } shares)
        {
            read = new MarketplaceListReadModel([.. read.Marketplaces.Select(entry => entry with { CheapestShare = shares.GetValueOrDefault(entry.Name) / Hundred })]);
        }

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
        Comparisons = await BuildComparisonsAsync(rows, ComparedGames.FirstOrDefault(game => game.Slug == mainGame?.Slug), cancellationToken);

        Metadata.OpenGraph.Card = new PageShareCard(Heading, ComparedGames.Select(game => new PageShareCardTile(game.Icon.ImageKey)));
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

    private async Task<IReadOnlyList<MarketplaceListGame>> BuildComparedGamesAsync(IReadOnlyList<GameMarketplacesReadModel> games, CancellationToken cancellationToken)
    {
        var faces = await gameFaces.GetAsync(cancellationToken);
        var comparedGames = new List<MarketplaceListGame>();
        foreach (var game in games)
        {
            // A game with a Markets page has the shares of that page, so that one marketplace never has two figures.
            var shares = await marketsReader.ReadCheapestSharesAsync(game.GameSlug, cancellationToken);
            var ranked = game.Marketplaces
                .Select(place => (Place: place, Percent: shares is null ? place.CheapestShare * Hundred : shares.GetValueOrDefault(place.Name)))
                .Where(entry => entry.Percent > 0m)
                .OrderByDescending(entry => entry.Percent).ThenBy(entry => entry.Place.Name, StringComparer.Ordinal).ToList();

            // Where one place has every lowest price there is nothing to compare.
            if (ranked.Count < 2)
            {
                continue;
            }

            var places = new List<MarketplaceListPlace>();
            foreach (var (place, percent) in ranked)
            {
                var path = MarketplaceProfileModel.MarketplaceListPath + place.Slug + "/";
                places.Add(new MarketplaceListPlace(
                    place.Name,
                    string.Create(CultureInfo.InvariantCulture, $"{Math.Round(percent)}%"),
                    percent,
                    place.HasProfile && await indexStates.ResolveAsync(path, cancellationToken) != IndexState.Hidden ? path : null));
            }

            var face = faces.GetValueOrDefault(game.GameSlug) ?? GameFace.None;
            var gapsPath = MarketsPaths.Of(game.GameSlug);
            comparedGames.Add(new MarketplaceListGame(
                game.GameSlug,
                game.GameName,
                new GamesMenuGame(game.GameName, "#" + game.GameSlug, face.ImageKey, face.Tint, face.FillsTile, face.LightHue, "#" + game.GameSlug),
                await indexStates.ResolveAsync(gapsPath, cancellationToken) == IndexState.Hidden ? null : gapsPath,
                places));
        }

        return comparedGames;
    }

    /// <summary>Pairs in the order of the smaller coverage of the two, so that the pairs with the most to compare come first.</summary>
    private async Task<IReadOnlyList<MarketplaceListComparison>> BuildComparisonsAsync(List<MarketplaceListRow> rows, MarketplaceListGame? mainGame, CancellationToken cancellationToken)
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
            new(marketplace.Name, mainGame?.Places.FirstOrDefault(place => place.Name == marketplace.Name)?.ShareText);
    }
}
