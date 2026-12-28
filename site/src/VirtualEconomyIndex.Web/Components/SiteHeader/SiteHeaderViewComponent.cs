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
using VirtualEconomyIndex.Web.Pages.Play.Overview;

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
    private const string IndexListPath = "/indexes/";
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
        var gamePages = GameNavigation.PagesOf(await navigationService.GetEntriesAsync(NavigationArea.Game, cancellationToken), hub);
        var requestPath = HttpContext.Request.Path.Value ?? HomePath;
        var games = gameEntries.Select(entry => CreateGame(entry, faces)).ToList();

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
            return [.. (await itemReader.ReadKnownAsync(gameSlug, cancellationToken)).Take(SearchItemCount)];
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
    /// The words of the bar, the same everywhere: every item, what went up and down, the gear sets and where to buy. In a game each leads
    /// to the page of the game; a page the game does not have is left out.
    /// </summary>
    private List<SiteHeaderLink> BuildMainLinks(string? hub, IReadOnlyList<NavigationEntry> headerEntries, IReadOnlyList<NavigationEntry> gamePages, string requestPath)
    {
        var database = hub is null ? null : DatabaseOf(hub, gamePages);
        return
        [
            .. new[]
            {
                database is null ? null : new SiteHeaderLink(localizer["Database"].Value, database.Path, IsInDatabase(hub!, requestPath), IconNames.List),
                LinkTo("Movers", MoversOverviewModel.PagePath, MoversOverviewModel.PagePath, IconNames.TrendingUp),
                hub is null ? LinkTo("Indexes", IndexListPath, IndexListPath, IconNames.Star) : IndexesOfTheSite(),
                LinkTo("Markets", MarketsPaths.Section, MarketplaceProfileModel.MarketplaceListPath, IconNames.Scale),
                LinkTo("Play", PlayOverviewModel.PagePath, PlayOverviewModel.PagePath, IconNames.Gamepad),
            }.OfType<SiteHeaderLink>(),
        ];

        // No game has a list of its own indexes, so in a game the word leads to the list of all games.
        SiteHeaderLink? IndexesOfTheSite() => headerEntries.Any(entry => entry.Path == IndexListPath)
            ? new SiteHeaderLink(localizer["Indexes"].Value, IndexListPath, false, IconNames.Star)
            : null;

        SiteHeaderLink? LinkTo(string word, string section, string sitePath, string icon)
        {
            if (hub is not null)
            {
                return PageInPlaceOf(section, gamePages) is { } page ? new SiteHeaderLink(localizer[word].Value, page.Path, IsInSectionOf(page, requestPath), icon) : null;
            }

            return headerEntries.Any(entry => entry.Path == sitePath)
                ? new SiteHeaderLink(localizer[word].Value, sitePath, requestPath.StartsWith(sitePath, StringComparison.Ordinal), icon)
                : null;
        }
    }

    /// <summary>Behind "More": the other pages of the game, then what the site offers for every game.</summary>
    private List<SiteHeaderLink> BuildMoreLinks(string? hub, IReadOnlyList<NavigationEntry> headerEntries, IReadOnlyList<NavigationEntry> gamePages, string requestPath)
    {
        var database = hub is null ? null : DatabaseOf(hub, gamePages);
        var ofGame = gamePages.Where(entry => entry.Path != hub && entry != database && !IsInTheBar(entry.InPlaceOf));
        var ofSite = headerEntries.Where(entry => PageInPlaceOf(entry.Path, gamePages) is null
            && (hub is null ? !IsInTheBar(entry.Path) : entry.Path is not (MarketplaceProfileModel.MarketplaceListPath or PlayOverviewModel.PagePath or IndexListPath)));
        return BuildLinks([.. ofGame.Concat(ofSite)], requestPath);

        static bool IsInTheBar(string? sitePath) =>
            sitePath is MarketsPaths.Section or PlayOverviewModel.PagePath or MoversOverviewModel.PagePath or IndexListPath or MarketplaceProfileModel.MarketplaceListPath;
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

    private GamesMenuGame CreateGame(NavigationEntry entry, IReadOnlyDictionary<string, GameFace> faces)
    {
        var gameSlug = entry.Path.Trim('/');
        var face = faces.GetValueOrDefault(gameSlug) ?? GameFace.None;
        var name = NavigationLabel.Resolve(entry, localizerFactory);
        return new GamesMenuGame(gameSlug, name, entry.Path, face.ImageKey, face.Tint, face.FillsTile);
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
