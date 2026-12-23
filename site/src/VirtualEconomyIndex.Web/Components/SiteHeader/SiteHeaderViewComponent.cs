using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GameSwitcher;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>
/// The global header (design document section 3.2). Its markup never depends on a cookie or on the signed-in state
/// (decision HOST-2): the sign-in link is replaced on the client through <c>data-account-region</c>.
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
    private const string MenuTargetIdentifier = "site-navigation";

    private readonly INavigationService navigationService;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<SiteHeaderViewComponent> localizer;
    private readonly IStringLocalizer<Shared> sharedLocalizer;
    private readonly IConfiguration configuration;

    public SiteHeaderViewComponent(
        INavigationService navigationService,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<SiteHeaderViewComponent> localizer,
        IStringLocalizer<Shared> sharedLocalizer,
        IConfiguration configuration)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.sharedLocalizer = sharedLocalizer ?? throw new ArgumentNullException(nameof(sharedLocalizer));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        var gameEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var currentGameSlug = ViewData[LayoutViewDataKeys.CurrentGameSlug] as string;
        var requestPath = HttpContext.Request.Path.Value ?? HomePath;

        var model = new SiteHeaderViewModel(
            SiteName: sharedLocalizer["SiteName"].Value,
            HomePath: HomePath,
            FullLogoPath: "/images/logo-full.svg",
            MarkLogoPath: "/images/logo-mark.svg",
            Games: BuildGames(gameEntries),
            CurrentGameSlug: currentGameSlug,
            NavigationLabel: localizer["PrimaryNavigationLabel"].Value,
            Links: BuildLinks(GameNavigation.ForGame(headerEntries, gameEntries, currentGameSlug), requestPath),
            ShowCurrencySelector: configuration.GetValue<bool>(CurrencySelectorEnabledKey),
            SignInLabel: localizer["SignIn"].Value,
            SignInPath: configuration.GetValue<bool>(AccountsEnabledKey) ? SignInPath : null,
            MenuLabel: localizer["Menu"].Value,
            MenuTargetIdentifier: MenuTargetIdentifier);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SiteHeader/Default.cshtml", model);
    }

    private List<GameSwitcherEntry> BuildGames(IReadOnlyList<NavigationEntry> entries) => entries
        .Select(entry => new GameSwitcherEntry(entry.Path.Replace("/", string.Empty, StringComparison.Ordinal), NavigationLabel.Resolve(entry, localizerFactory)))
        .ToList();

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
