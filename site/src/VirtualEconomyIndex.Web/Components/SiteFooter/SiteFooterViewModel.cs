namespace VirtualEconomyIndex.Web.Components.SiteFooter;

/// <summary>The data the footer view prints (design document section 3.3).</summary>
public sealed record SiteFooterViewModel(
    string NavigationLabel,
    IReadOnlyList<SiteFooterColumn> Columns,
    IReadOnlyList<SiteFooterLink> LegalLinks,
    bool ShowConsentSettings,
    string ConsentSettingsLabel,
    string DataLineText,
    string DataLineLinkText,
    string DataLineLinkPath,
    string Disclaimer,
    string OperatorName,
    string OperatorRegistration,
    string OperatorAddress,
    string CopyrightText,
    string ChartsAttributionText,
    string ChartsAttributionUrl);
