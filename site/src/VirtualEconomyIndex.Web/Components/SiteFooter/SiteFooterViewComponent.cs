using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteHeader;
using VirtualEconomyIndex.Web.Features.Consent;
using VirtualEconomyIndex.Web.Features.ImportedHistory;

namespace VirtualEconomyIndex.Web.Components.SiteFooter;

/// <summary>
/// The site footer (design document section 3.3), the same on every page. Every column is one distinct <see cref="NavigationEntry.ParentPath"/> among
/// the footer entries; its heading is the text <c>Heading{path}</c> of the footer, else the label of the footer or header entry whose path equals that value. A group
/// without such an entry is skipped and logged as a warning, once per group in the life of the process: the navigation
/// entries are fixed at start, so the same group is missing on every page until the feature that owns its heading ships
/// (for example <c>/indexes/</c> before the index list page, task WEB-039), and one line says so. Footer entries without a parent path are the headings
/// themselves and are not printed as links. A legal link, and the link of the data line, is printed only while its content
/// file is served (<see cref="INavigationTargetAvailability"/>), so the footer never links to a page that answers 404.
/// </summary>
public sealed partial class SiteFooterViewComponent : ViewComponent
{
    private const string DisclaimerKey = "Disclaimer";
    private const string DataSourcesPath = "/methodology/data-sources/";
    private const string TradingViewUrl = "https://www.tradingview.com/";

    private static readonly (string ResourceKey, string Path)[] LegalPages =
    [
        ("LegalPrivacy", "/legal/privacy/"),
        ("LegalTerms", "/legal/terms/"),
        ("LegalCookies", "/legal/cookies/"),
        ("LegalAffiliateDisclosure", "/legal/affiliate-disclosure/"),
        ("LegalAccessibility", "/legal/accessibility/"),
    ];

    /// <summary>Operator details in print order; an empty value (for example no business registration) is left out.</summary>
    private static readonly string[] OperatorDetailKeys = ["OperatorName", "OperatorRegistration", "OperatorAddress"];

    /// <summary>The groups whose missing heading was already logged by this process.</summary>
    private static readonly ConcurrentDictionary<string, bool> LoggedGroupsWithoutHeading = new(StringComparer.Ordinal);

    private readonly INavigationService navigationService;
    private readonly INavigationTargetAvailability availability;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<SiteFooterViewComponent> localizer;
    private readonly IStringLocalizer<Shared> sharedLocalizer;
    private readonly IConfiguration configuration;
    private readonly IDisplayClock clock;
    private readonly ConsentOptions consent;
    private readonly ImportedHistoryRules importedHistory;
    private readonly ILogger<SiteFooterViewComponent> logger;

    public SiteFooterViewComponent(
        INavigationService navigationService,
        INavigationTargetAvailability availability,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<SiteFooterViewComponent> localizer,
        IStringLocalizer<Shared> sharedLocalizer,
        IConfiguration configuration,
        IDisplayClock clock,
        IOptions<ConsentOptions> consent,
        ImportedHistoryRules importedHistory,
        ILogger<SiteFooterViewComponent> logger)
    {
        this.navigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        this.availability = availability ?? throw new ArgumentNullException(nameof(availability));
        this.localizerFactory = localizerFactory ?? throw new ArgumentNullException(nameof(localizerFactory));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.sharedLocalizer = sharedLocalizer ?? throw new ArgumentNullException(nameof(sharedLocalizer));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.consent = consent?.Value ?? throw new ArgumentNullException(nameof(consent));
        this.importedHistory = importedHistory ?? throw new ArgumentNullException(nameof(importedHistory));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;
        var footerEntries = await navigationService.GetEntriesAsync(NavigationArea.Footer, cancellationToken);
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);

        var gameEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var columns = BuildColumns(footerEntries, headerEntries);
        var legalLinks = new List<SiteFooterLink>();
        foreach (var page in LegalPages)
        {
            if (await availability.IsContentAvailableAsync(page.Path, cancellationToken))
            {
                legalLinks.Add(new SiteFooterLink(localizer[page.ResourceKey].Value, page.Path));
            }
        }

        var dataSourcesAvailable = await availability.IsContentAvailableAsync(DataSourcesPath, cancellationToken);
        var year = clock.UtcNow.Year.ToString(CultureInfo.InvariantCulture);
        var operatorDetails = OperatorDetailKeys
            .Select(key => localizer[key].Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToList();

        var model = new SiteFooterViewModel(
            SiteName: sharedLocalizer["SiteName"].Value,
            NavigationLabel: localizer["NavigationLabel"].Value,
            GamesHeading: localizer["Games"].Value,
            Games: [.. gameEntries.Select(entry => new SiteFooterLink(NavigationLabel.Resolve(entry, localizerFactory), entry.Path))],
            Columns: columns,
            LegalLinks: legalLinks,
            ShowCurrencySelector: configuration.GetValue<bool>(SiteHeaderViewComponent.CurrencySelectorEnabledKey),
            ShowConsentSettings: consent.AppliesTo(HttpContext.RequestedPath()),
            ConsentSettingsLabel: localizer["CookieSettings"].Value,
            DataLineText: localizer["DataLine"].Value,
            DataLineLinkText: localizer["DataLineLink"].Value,
            DataLineLinkPath: dataSourcesAvailable ? DataSourcesPath : null,
            Disclaimer: ResolveDisclaimer(),
            OperatorDetails: operatorDetails,
            CopyrightText: string.Format(CultureInfo.CurrentCulture, localizer["Copyright"].Value, year),
            ChartsAttributionText: localizer["ChartsByTradingView"].Value,
            ChartsAttributionUrl: TradingViewUrl,
            HistoryCredits: [.. importedHistory.Credits.Select(credit => new SiteFooterLink(localizer["HistoryCredit." + credit.Key, credit.Value.Name].Value, credit.Value.Url))]);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SiteFooter/Default.cshtml", model);
    }

    private List<SiteFooterColumn> BuildColumns(IReadOnlyList<NavigationEntry> footerEntries, IReadOnlyList<NavigationEntry> headerEntries)
    {
        var headings = footerEntries.Where(entry => entry.ParentPath is null).Concat(headerEntries)
            .GroupBy(entry => entry.Path, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        var columns = new List<(int Order, SiteFooterColumn Column)>();
        foreach (var group in footerEntries.Where(entry => entry.ParentPath is not null).GroupBy(entry => entry.ParentPath!, StringComparer.Ordinal))
        {
            if (!headings.TryGetValue(group.Key, out var headingEntry))
            {
                if (LoggedGroupsWithoutHeading.TryAdd(group.Key, true))
                {
                    LogColumnWithoutHeading(logger, group.Key);
                }

                continue;
            }

            var links = group
                .Select(entry => new SiteFooterLink(NavigationLabel.Resolve(entry, localizerFactory), entry.Path))
                .ToList();
            var ownHeading = localizer["Heading" + group.Key];
            columns.Add((headingEntry.Order, new SiteFooterColumn(ownHeading.ResourceNotFound ? NavigationLabel.Resolve(headingEntry, localizerFactory) : ownHeading.Value, links)));
        }

        return columns.OrderBy(column => column.Order).Select(column => column.Column).ToList();
    }

    private string ResolveDisclaimer()
    {
        if (ViewData[LayoutViewDataKeys.CurrentGameSlug] is string { Length: > 0 } gameSlug)
        {
            var gameDisclaimer = localizer[DisclaimerKey + gameSlug];
            if (!gameDisclaimer.ResourceNotFound)
            {
                return gameDisclaimer.Value;
            }
        }

        return localizer[DisclaimerKey].Value;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Footer navigation group \"{ParentPath}\" has no footer or header entry with that path and is skipped; this is logged once per process.")]
    private static partial void LogColumnWithoutHeading(ILogger logger, string parentPath);
}
