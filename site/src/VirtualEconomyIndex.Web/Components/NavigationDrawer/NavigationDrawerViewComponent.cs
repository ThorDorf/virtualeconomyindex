using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GameSwitcher;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Components.NavigationDrawer;

/// <summary>
/// The dialog the header menu button opens below 1024 px (design document section 3.2). It builds the same data as
/// <see cref="SiteHeaderViewComponent"/> and, like the header, never depends on a cookie or on the signed-in state
/// (decision HOST-2). Without JavaScript the dialog stays closed and the menu button jumps to the footer navigation.
/// </summary>
public sealed class NavigationDrawerViewComponent : ViewComponent
{
    private const string HomePath = "/";
    private const string SignInPath = "/account/sign-in/";
    private const string DefaultIdentifierPrefix = "navigation-drawer";

    private readonly INavigationService navigationService;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<NavigationDrawerViewComponent> localizer;
    private readonly IConfiguration configuration;

    public NavigationDrawerViewComponent(
        INavigationService navigationService,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<NavigationDrawerViewComponent> localizer,
        IConfiguration configuration)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>Builds the drawer.</summary>
    /// <param name="identifierPrefix">The start of every <c>id</c> the drawer owns; the style guide passes another one so that its sample does not repeat the ids of the real drawer.</param>
    /// <param name="games">The game switcher entries; <c>null</c> reads <see cref="NavigationArea.HeaderGameMenu"/>.</param>
    /// <param name="links">The primary navigation links; <c>null</c> reads <see cref="NavigationArea.Header"/> and marks the entry of the request path as current.</param>
    public async Task<IViewComponentResult> InvokeAsync(
        string identifierPrefix = DefaultIdentifierPrefix,
        IReadOnlyList<GameSwitcherEntry>? games = null,
        IReadOnlyList<SiteHeaderLink>? links = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifierPrefix);

        var cancellationToken = HttpContext.RequestAborted;
        var gameList = games ?? await BuildGamesAsync(cancellationToken);
        var linkList = links ?? await BuildLinksAsync(cancellationToken);

        var model = new NavigationDrawerViewModel(
            IdentifierPrefix: identifierPrefix,
            Title: localizer["Title"].Value,
            CloseLabel: localizer["Close"].Value,
            Games: gameList,
            CurrentGameSlug: ViewData[LayoutViewDataKeys.CurrentGameSlug] as string,
            NavigationLabel: localizer["NavigationLabel"].Value,
            Links: linkList,
            ShowCurrencySelector: configuration.GetValue<bool>(SiteHeaderViewComponent.CurrencySelectorEnabledKey),
            SignInLabel: localizer["SignIn"].Value,
            SignInPath: configuration.GetValue<bool>(SiteHeaderViewComponent.AccountsEnabledKey) ? SignInPath : null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/NavigationDrawer/Default.cshtml", model);
    }

    private async Task<IReadOnlyList<GameSwitcherEntry>> BuildGamesAsync(CancellationToken cancellationToken)
    {
        var entries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        return entries
            .Select(entry => new GameSwitcherEntry(entry.Path.Replace("/", string.Empty, StringComparison.Ordinal), NavigationLabel.Resolve(entry, localizerFactory)))
            .ToList();
    }

    /// <summary>The same rule as the header: the longest matching path is current; a path of <c>/</c> matches only the home page.</summary>
    private async Task<IReadOnlyList<SiteHeaderLink>> BuildLinksAsync(CancellationToken cancellationToken)
    {
        var entries = GameNavigation.ForGame(
            await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken),
            await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken),
            ViewData[LayoutViewDataKeys.CurrentGameSlug] as string);
        var requestPath = HttpContext.Request.Path.Value ?? HomePath;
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
