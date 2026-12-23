using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;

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

    private readonly INavigationService navigationService;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<SiteHeaderViewComponent> localizer;
    private readonly IStringLocalizer<Shared> sharedLocalizer;
    private readonly GameFaces gameFaces;
    private readonly IConfiguration configuration;
    private readonly ILogger<SiteHeaderViewComponent> logger;

    public SiteHeaderViewComponent(
        INavigationService navigationService,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<SiteHeaderViewComponent> localizer,
        IStringLocalizer<Shared> sharedLocalizer,
        GameFaces gameFaces,
        IConfiguration configuration,
        ILogger<SiteHeaderViewComponent> logger)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.sharedLocalizer = sharedLocalizer ?? throw new ArgumentNullException(nameof(sharedLocalizer));
        this.gameFaces = gameFaces ?? throw new ArgumentNullException(nameof(gameFaces));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        var gameEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var faces = await ReadFacesAsync(gameEntries.Count, cancellationToken);
        var games = gameEntries.Select(entry => CreateGame(entry, faces)).ToList();
        var hub = GameNavigation.HubOf(gameEntries, ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
        var gamePages = GameNavigation.PagesOf(await navigationService.GetEntriesAsync(NavigationArea.Game, cancellationToken), hub);
        var requestPath = HttpContext.Request.Path.Value ?? HomePath;

        var model = new SiteHeaderViewModel(
            SiteName: sharedLocalizer["SiteName"].Value,
            HomePath: HomePath,
            MarkLogoPath: "/images/logo-mark.svg",
            Games: games,
            CurrentGame: games.Find(game => game.Path == hub),
            NavigationLabel: localizer["PrimaryNavigationLabel"].Value,
            SiteLinks: BuildSiteLinks(headerEntries, gamePages, requestPath),
            GameLinks: BuildLinks([.. gamePages.Where(entry => entry.InPlaceOf is null && entry.Path != hub)], requestPath),
            SignInLabel: localizer["SignIn"].Value,
            SignInPath: configuration.GetValue<bool>(AccountsEnabledKey) ? SignInPath : null,
            SearchPath: Pages.Search.Results.SearchModel.SearchPath,
            SearchLabel: localizer["Search"].Value,
            ProfileLabel: localizer["Profile"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View(requestPath == HomePath ? "/Components/SiteHeader/Landing.cshtml" : "/Components/SiteHeader/Default.cshtml", model);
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "The pictures of the games in the menu could not be read.")]
    private partial void LogPicturesMissing(Exception exception);

    /// <summary>
    /// The words of the bar never change; while a page of a game is open they lead to the page of that game where it has one.
    /// A word is current on every page of its section, such as "What moved" on the falls of one game.
    /// </summary>
    private List<SiteHeaderLink> BuildSiteLinks(IReadOnlyList<NavigationEntry> headerEntries, IReadOnlyList<NavigationEntry> gamePages, string requestPath) =>
        [.. headerEntries.Select(entry =>
        {
            var ofGame = gamePages.FirstOrDefault(page => page.InPlaceOf == entry.Path);
            var isCurrent = requestPath.StartsWith(SectionOf(entry.Path, 1), StringComparison.Ordinal)
                || (ofGame is not null && requestPath.StartsWith(SectionOf(ofGame.Path, 2), StringComparison.Ordinal));
            return new SiteHeaderLink(NavigationLabel.Resolve(entry, localizerFactory), ofGame?.Path ?? entry.Path, isCurrent, entry.Icon);
        })];

    /// <summary>The first parts of a path: <c>/cs2/movers/</c> of <c>/cs2/movers/gainers/</c>.</summary>
    private static string SectionOf(string path, int partCount) =>
        "/" + string.Join('/', path.Split('/', StringSplitOptions.RemoveEmptyEntries).Take(partCount)) + "/";

    private GamesMenuGame CreateGame(NavigationEntry entry, IReadOnlyDictionary<string, GameFace> faces)
    {
        var gameSlug = entry.Path.Trim('/');
        var face = faces.GetValueOrDefault(gameSlug) ?? GameFace.None;
        var name = NavigationLabel.Resolve(entry, localizerFactory);
        return new GamesMenuGame(name, entry.Path, face.ImageKey, face.Tint, face.FillsTile);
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
