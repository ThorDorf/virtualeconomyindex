using VirtualEconomyIndex.Web.Components.GameSwitcher;
using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Components.NavigationDrawer;

/// <summary>The data the drawer view prints (design document section 3.2, mobile and tablet paragraph).</summary>
/// <param name="IdentifierPrefix">The start of every <c>id</c> the drawer owns, so that a second drawer on the same page stays free of duplicates.</param>
/// <param name="Title">The heading of the dialog, which names it.</param>
/// <param name="CloseLabel">The accessible name of the close button.</param>
/// <param name="Games">The entries of the game switcher.</param>
/// <param name="CurrentGameSlug">The game the visitor is in, or <c>null</c>.</param>
/// <param name="NavigationLabel">The accessible name of the primary navigation.</param>
/// <param name="Links">The primary navigation links.</param>
/// <param name="ShowCurrencySelector">Whether <c>Features:CurrencySelector</c> is true.</param>
/// <param name="SignInLabel">The text of the sign-in link.</param>
/// <param name="SignInPath">The target of the sign-in link; null while accounts are switched off, and the link is then left out.</param>
public sealed record NavigationDrawerViewModel(
    string IdentifierPrefix,
    string Title,
    string CloseLabel,
    IReadOnlyList<GameSwitcherEntry> Games,
    string? CurrentGameSlug,
    string NavigationLabel,
    IReadOnlyList<SiteHeaderLink> Links,
    bool ShowCurrencySelector,
    string SignInLabel,
    string? SignInPath)
{
    /// <summary>The <c>id</c> of the heading that names the dialog.</summary>
    public string TitleIdentifier => IdentifierPrefix + "-title";

    /// <summary>The <c>id</c> of the colour-blind palette switch inside the theme switch (the header holds the original).</summary>
    public string PaletteIdentifier => IdentifierPrefix + "-change-palette";
}
