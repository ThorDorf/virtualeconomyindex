using VirtualEconomyIndex.Web.Components.GameSwitcher;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>The data the header view prints (design document section 3.2). <see cref="SignInPath"/> is null while accounts are switched off; the sign-in link is then left out.</summary>
public sealed record SiteHeaderViewModel(
    string SiteName,
    string HomePath,
    string FullLogoPath,
    string MarkLogoPath,
    IReadOnlyList<GameSwitcherEntry> Games,
    string? CurrentGameSlug,
    string NavigationLabel,
    IReadOnlyList<SiteHeaderLink> Links,
    bool ShowCurrencySelector,
    string SignInLabel,
    string? SignInPath,
    string MenuLabel,
    string MenuTargetIdentifier);
