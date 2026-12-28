namespace VirtualEconomyIndex.Web.Components.SiteFooter;

/// <summary>
/// The data the footer view prints (design document section 3.3). <see cref="DataLineLinkPath"/> is null while the data
/// sources page is not served; the data line is then printed without its link.
/// </summary>
public sealed record SiteFooterViewModel(
    string SiteName,
    string NavigationLabel,
    string GamesHeading,
    IReadOnlyList<SiteFooterLink> Games,
    IReadOnlyList<SiteFooterColumn> Columns,
    IReadOnlyList<SiteFooterLink> LegalLinks,
    bool ShowCurrencySelector,
    bool ShowConsentSettings,
    string ConsentSettingsLabel,
    string DataLineText,
    string DataLineLinkText,
    string? DataLineLinkPath,
    string Disclaimer,
    IReadOnlyList<string> OperatorDetails,
    string CopyrightText,
    string ChartsAttributionText,
    string ChartsAttributionUrl,
    IReadOnlyList<SiteFooterLink> HistoryCredits);
