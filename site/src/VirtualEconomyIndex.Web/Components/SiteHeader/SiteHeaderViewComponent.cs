using VirtualEconomyIndex.Web.Features.Images;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>
/// The global header (design document section 3.2). Its markup never depends on a cookie or on the signed-in state
/// (decision HOST-2). The link says "Account" to everybody, which is right either way: the sign-in page sends who is signed in on
/// to the account.
/// </summary>
public sealed class SiteHeaderViewComponent : ViewComponent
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
    private readonly IOptions<GamesMenuOptions> gamePictures;
    private readonly IItemImageUrlProvider imageUrlProvider;
    private readonly IConfiguration configuration;

    public SiteHeaderViewComponent(
        INavigationService navigationService,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<SiteHeaderViewComponent> localizer,
        IStringLocalizer<Shared> sharedLocalizer,
        IOptions<GamesMenuOptions> gamePictures,
        IItemImageUrlProvider imageUrlProvider,
        IConfiguration configuration)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.sharedLocalizer = sharedLocalizer ?? throw new ArgumentNullException(nameof(sharedLocalizer));
        this.gamePictures = gamePictures ?? throw new ArgumentNullException(nameof(gamePictures));
        this.imageUrlProvider = imageUrlProvider ?? throw new ArgumentNullException(nameof(imageUrlProvider));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        var gameEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var games = gameEntries.Select(CreateGame).ToList();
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
            SignInPath: configuration.GetValue<bool>(AccountsEnabledKey) ? SignInPath : null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SiteHeader/Default.cshtml", model);
    }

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

    private const int GamePictureWidthPixels = 256;

    private GamesMenuGame CreateGame(NavigationEntry entry)
    {
        var picture = gamePictures.Value.Games.GetValueOrDefault(entry.Path.Trim('/'));
        var name = NavigationLabel.Resolve(entry, localizerFactory);
        return new GamesMenuGame(name, entry.Path, imageUrlProvider.GetUrl(picture?.Picture, GamePictureWidthPixels), ItemTintColour.AttributeValue(picture?.Tint));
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
