using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The home page <c>/</c> (design document section 11.2): the visitor chooses a game. Every game is a tile
/// with what its set of gear did in 7, 30 or 90 days; below them stand the moves of the week. Sections of other features are hosted through
/// <see cref="IPageSectionLoader{TContext}"/>. A game is listed only while its hub answers, that is while a
/// <see cref="NavigationArea.HeaderGameMenu"/> entry links to it (owner report 2026-12-20: the link to <c>/cs2/</c> answered
/// 404 before the game hub was built); the sections still receive every released game.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Home)]
public sealed class HomeModel(
    IGameListQuery gameListQuery,
    INavigationService navigationService,
    HomeStageBuilder stageBuilder,
    HomeOfferReader offerReader,
    IPageSectionLoader<HomePageContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IOrganizationNodeBuilder organizationNodeBuilder,
    IStringLocalizer<HomeModel> text,
    IOptions<HigherOrLowerOptions> gameOptions) : PublicPageModel
{
    public const string Path = "/";

    public const string HomeCacheTag = "home";

    /// <summary>A section of this order stands right below the opening of the page.</summary>
    public const int FirstSectionOrder = -100;

    public const string AllPricesCacheTag = "prices:all";

    /// <summary>The hour from which the daily games have new prices.</summary>
    public int NewRoundHourUtc { get; } = gameOptions.Value.NewPricesFromHourUtc;

    /// <summary>The games to choose from, in the order of the game list.</summary>
    public IReadOnlyList<HomeGame> Games { get; private set; } = [];

    /// <summary>What a visitor can do here, each with a result of today.</summary>
    public IReadOnlyList<HomeOffer> Offers { get; private set; } = [];

    /// <summary>The largest move of each game this week, or null without any.</summary>
    public GameHubMoves? Moves { get; private set; }

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    /// <summary>The hub of a game, for example <c>/cs2/</c>; the same path the game switcher links to.</summary>
    public static string GameHubPath(string gameSlug) => "/" + gameSlug + "/";

    /// <summary>The page of an item, for example <c>/cs2/items/ak-47-redline/</c>.</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var context = new HomePageContext((await gameListQuery.GetAsync(cancellationToken)).Games);
        var games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        Games = await stageBuilder.BuildGamesAsync(games, cancellationToken);
        Offers = await offerReader.ReadAsync(Games, cancellationToken);
        Moves = await stageBuilder.BuildMovesAsync(Games, cancellationToken);
        Sections = await sectionLoader.LoadAsync(context, cancellationToken);

        this.SetPageType(WebPageTypes.Home);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = Games.Count > 1
            ? text["Description", Games.Count.ToString(CultureInfo.InvariantCulture)].Value
            : text["DescriptionWithoutCount"].Value;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(HomeCacheTag);
        Metadata.CacheTags.Add(AllPricesCacheTag);
        foreach (var node in organizationNodeBuilder.Build())
        {
            Metadata.StructuredData.Add(node);
        }

        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCardTitle"].Value, Games.Select(game => game.Star).OfType<HomeStar>().Select(star => new PageShareCardTile(star.ImageKey, star.CardPriceText)));
        return Page();
    }

    private async Task<List<GameListEntryReadModel>> SelectGamesWithHubAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        var hubEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var hubPaths = hubEntries.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        return games.Where(game => hubPaths.Contains(GameHubPath(game.Slug))).ToList();
    }
}
