using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;
using VirtualEconomyIndex.Web.Pages.Movers.Overview;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>
/// The global header (design document section 3.2). Its markup never depends on a cookie or on the signed-in state
/// (decision HOST-2). The link says "Account" to everybody, which is right either way: the sign-in page sends who is signed in on
/// to the account.
/// </summary>
public sealed partial class SiteHeaderViewComponent : ViewComponent
{
    /// <summary>Configuration key of the flag that shows the currency selector (architecture document section 8).</summary>
    public const string CurrencySelectorEnabledKey = "Features:CurrencySelector";

    /// <summary>
    /// Configuration key of the flag that shows the sign-in link. Accounts ship in phase 2 (decision TECH-11); until then
    /// <c>/account/sign-in/</c> does not exist, so the flag is off when it is not configured and no link points there.
    /// </summary>
    public const string AccountsEnabledKey = "Features:Accounts";

    private const string HomePath = "/";
    private const string SignInPath = "/account/sign-in/";
    private const int SearchItemCount = 5;

    private readonly INavigationService navigationService;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<SiteHeaderViewComponent> localizer;
    private readonly IStringLocalizer<Shared> sharedLocalizer;
    private readonly GameFaces gameFaces;
    private readonly GameHubItemReader itemReader;
    private readonly IConfiguration configuration;
    private readonly ILogger<SiteHeaderViewComponent> logger;

    public SiteHeaderViewComponent(
        INavigationService navigationService,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<SiteHeaderViewComponent> localizer,
        IStringLocalizer<Shared> sharedLocalizer,
        GameFaces gameFaces,
        GameHubItemReader itemReader,
        IConfiguration configuration,
        ILogger<SiteHeaderViewComponent> logger)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.sharedLocalizer = sharedLocalizer ?? throw new ArgumentNullException(nameof(sharedLocalizer));
        this.gameFaces = gameFaces ?? throw new ArgumentNullException(nameof(gameFaces));
        this.itemReader = itemReader ?? throw new ArgumentNullException(nameof(itemReader));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        var gameEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var faces = await ReadFacesAsync(gameEntries.Count, cancellationToken);
        var hub = GameNavigation.HubOf(gameEntries, ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
        var pagesOfGames = await navigationService.GetEntriesAsync(NavigationArea.Game, cancellationToken);
        var gamePages = GameNavigation.PagesOf(pagesOfGames, hub);
        var requestPath = HttpContext.Request.Path.Value ?? HomePath;
        var games = gameEntries.Select(entry => CreateGame(entry, faces, SamePageOf(entry.Path, hub, gamePages, pagesOfGames, requestPath))).ToList();

        var model = new SiteHeaderViewModel(
            SiteName: sharedLocalizer["SiteName"].Value,
            HomePath: HomePath,
            Games: games,
            CurrentGame: games.Find(game => game.Path == hub),
            NavigationLabel: localizer["PrimaryNavigationLabel"].Value,
            HomeLink: new SiteHeaderLink(localizer["GameHome"].Value, hub ?? HomePath, requestPath == (hub ?? HomePath), IconNames.Home),
            MainLinks: BuildMainLinks(hub, headerEntries, gamePages, requestPath),
            MoreLinks: BuildMoreLinks(hub, headerEntries, gamePages, requestPath),
            MoreLabel: localizer["More"].Value,
            SearchItems: hub is null ? [] : await ReadSearchItemsAsync(hub.Trim('/'), cancellationToken),
            SignInPath: configuration.GetValue<bool>(AccountsEnabledKey) ? SignInPath : null,
            SearchLabel: localizer["Search"].Value,
            ProfileLabel: localizer["Profile"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SiteHeader/Default.cshtml", model);
    }

    /// <summary>The header stands on the error pages too, so a failure costs the pictures and not the page.</summary>
    private async Task<IReadOnlyDictionary<string, GameFace>> ReadFacesAsync(int gameCount, CancellationToken cancellationToken)
    {
        if (gameCount == 0)
        {
            return new Dictionary<string, GameFace>(StringComparer.Ordinal);
        }

        try
        {
            return await gameFaces.GetAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogPicturesMissing(exception);
            return new Dictionary<string, GameFace>(StringComparer.Ordinal);
        }
    }

    /// <summary>The items every player of the game knows, for the search before anything is typed; none after a failure.</summary>
    private async Task<IReadOnlyList<GameHubItem>> ReadSearchItemsAsync(string gameSlug, CancellationToken cancellationToken)
    {
        try
        {
            return [.. (await itemReader.ReadKnownAsync(gameSlug, null, cancellationToken)).Take(SearchItemCount)];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogSearchItemsMissing(exception);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The items in the search of the header could not be read.")]
    private partial void LogSearchItemsMissing(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The pictures of the games in the menu could not be read.")]
    private partial void LogPicturesMissing(Exception exception);

    /// <summary>
    /// The three words of the bar. In a game its database, its markets, or what moved in a game without a comparison of markets,
    /// and its games to play. Outside a game what moved, the marketplaces and the games to play stand in the same places. A page the
    /// game does not have is that of the whole site.
    /// </summary>
    private List<SiteHeaderLink> BuildMainLinks(string? hub, IReadOnlyList<NavigationEntry> headerEntries, IReadOnlyList<NavigationEntry> gamePages, string requestPath)
    {
        var database = hub is null ? null : DatabaseOf(hub, gamePages);
        var movers = LinkTo("Movers", MoversOverviewModel.PagePath, IconNames.TrendingUp);
        var markets = PageInPlaceOf(MarketsPaths.Section, gamePages) is { } ofGame
            ? new SiteHeaderLink(localizer["Markets"].Value, ofGame.Path, IsInSectionOf(ofGame, requestPath), IconNames.Scale)
            : LinkTo("Markets", MarketplaceProfileModel.MarketplaceListPath, IconNames.Scale);
        var play = LinkTo("Play", HigherOrLowerPaths.Default, IconNames.Gamepad);
        if (hub is null || database is null)
        {
            return [.. new[] { movers, hub is null ? markets : null, play }.OfType<SiteHeaderLink>()];
        }

        var first = new SiteHeaderLink(localizer["Database"].Value, database.Path, IsInDatabase(hub, requestPath), IconNames.List);
        var hasMarkets = PageInPlaceOf(MarketsPaths.Section, gamePages) is not null;
        return [.. new[] { first, hasMarkets ? markets : movers, play }.OfType<SiteHeaderLink>()];

        SiteHeaderLink? LinkTo(string word, string sitePath, string icon)
        {
            if (PageInPlaceOf(sitePath, gamePages) is { } page)
            {
                return new SiteHeaderLink(localizer[word].Value, page.Path, IsInSectionOf(page, requestPath), icon);
            }

            return headerEntries.FirstOrDefault(entry => entry.Path == sitePath) is { } site
                ? new SiteHeaderLink(localizer[word].Value, site.Path, requestPath.StartsWith(SectionOf(site.Path, 1), StringComparison.Ordinal), icon)
                : null;
        }
    }

    /// <summary>
    /// What the menu holds beside the games: the other pages of the game, then what the site offers for every game. The comparison
    /// of marketplaces is left out in a game, because it says nothing about a game that has no page of its own there.
    /// </summary>
    private List<SiteHeaderLink> BuildMoreLinks(string? hub, IReadOnlyList<NavigationEntry> headerEntries, IReadOnlyList<NavigationEntry> gamePages, string requestPath)
    {
        var database = hub is null ? null : DatabaseOf(hub, gamePages);
        var hasMarkets = PageInPlaceOf(MarketsPaths.Section, gamePages) is not null;
        var ofGame = gamePages.Where(entry => entry.Path != hub && entry != database && !IsInTheBar(entry.InPlaceOf));
        var ofSite = headerEntries.Where(entry => PageInPlaceOf(entry.Path, gamePages) is null
            && !IsInTheBar(entry.Path)
            && entry.Path != MarketplaceProfileModel.MarketplaceListPath);
        return BuildLinks([.. ofGame.Concat(ofSite).OrderBy(entry => (entry.InPlaceOf ?? entry.Path) != MoversOverviewModel.PagePath)], requestPath);

        bool IsInTheBar(string? sitePath) => sitePath switch
        {
            MarketsPaths.Section or HigherOrLowerPaths.Default => true,
            MoversOverviewModel.PagePath => !hasMarkets,
            _ => false,
        };
    }

    /// <summary>The page of another game that is like the one the visitor is on, so that a change of game keeps the section.</summary>
    private static string SamePageOf(
        string gameHub, string? hub, IReadOnlyList<NavigationEntry> gamePages, IReadOnlyList<NavigationEntry> pagesOfGames, string requestPath)
    {
        if (hub is null)
        {
            return gameHub;
        }

        var pages = GameNavigation.PagesOf(pagesOfGames, gameHub);
        if (IsInDatabase(hub, requestPath))
        {
            return DatabaseOf(gameHub, pages)?.Path ?? gameHub;
        }

        var current = gamePages.FirstOrDefault(entry => entry.InPlaceOf is not null && IsInSectionOf(entry, requestPath));
        return current is null ? gameHub : PageInPlaceOf(current.InPlaceOf!, pages)?.Path ?? gameHub;
    }

    private static NavigationEntry? DatabaseOf(string hub, IReadOnlyList<NavigationEntry> pages) =>
        pages.FirstOrDefault(entry => entry.Path == GameHubPaths.AllItems(hub.Trim('/')));

    private static NavigationEntry? PageInPlaceOf(string sitePath, IReadOnlyList<NavigationEntry> pages) =>
        pages.FirstOrDefault(entry => entry.InPlaceOf == sitePath);

    /// <summary>The list of all items and the page of one item.</summary>
    private static bool IsInDatabase(string hub, string requestPath) =>
        requestPath.StartsWith(GameHubPaths.AllItems(hub.Trim('/')), StringComparison.Ordinal)
        || requestPath.StartsWith(hub + "items/", StringComparison.Ordinal);

    private static bool IsInSectionOf(NavigationEntry entry, string requestPath) =>
        requestPath.StartsWith(SectionOf(entry.Path, 2), StringComparison.Ordinal);

    /// <summary>The first parts of a path: <c>/cs2/movers/</c> of <c>/cs2/movers/gainers/</c>.</summary>
    private static string SectionOf(string path, int partCount) =>
        "/" + string.Join('/', path.Split('/', StringSplitOptions.RemoveEmptyEntries).Take(partCount)) + "/";

    private GamesMenuGame CreateGame(NavigationEntry entry, IReadOnlyDictionary<string, GameFace> faces, string samePagePath)
    {
        var gameSlug = entry.Path.Trim('/');
        var face = faces.GetValueOrDefault(gameSlug) ?? GameFace.None;
        var name = NavigationLabel.Resolve(entry, localizerFactory);
        return new GamesMenuGame(name, entry.Path, face.ImageKey, face.Tint, face.FillsTile, face.LightHue, samePagePath);
    }

    /// <summary>
    /// An entry is current when the request path starts with its path. When entries are nested the longest matching path
    /// wins, so one link at most carries <c>aria-current</c>; a path of <c>/</c> matches only the home page.
    /// </summary>
    private List<SiteHeaderLink> BuildLinks(IReadOnlyList<NavigationEntry> entries, string requestPath)
    {
        var current = entries
            .Where(entry => Matches(entry.Path, requestPath))
            .OrderByDescending(entry => entry.Path.Length)
            .FirstOrDefault();

        return entries
            .Select(entry => new SiteHeaderLink(NavigationLabel.Resolve(entry, localizerFactory), entry.Path, ReferenceEquals(entry, current)))
            .ToList();
    }

    private static bool Matches(string entryPath, string requestPath) =>
        entryPath == HomePath
            ? requestPath == HomePath
            : requestPath.StartsWith(entryPath, StringComparison.Ordinal);
}
