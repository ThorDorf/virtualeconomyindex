using VirtualEconomyIndex.Web.Components.GameSwitcher;
using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the NavigationDrawer style guide entry (convention C5 of the DES task file).</summary>
public static class NavigationDrawerFixtures
{
    /// <summary>The start of the ids of the sample drawers, so that they do not repeat the ids of the real drawer on the same page.</summary>
    public const string IdentifierPrefix = "navigation-drawer-example";

    /// <summary>The path of the entry that is current in the <c>open-current-entry</c> case.</summary>
    public const string CurrentPath = "/calculators/";

    /// <summary>One case of the entry.</summary>
    /// <param name="Name">The case name after <c>navigation-drawer--</c>.</param>
    /// <param name="Title">The heading of the case.</param>
    /// <param name="CurrentPath">The path whose link is current, or <c>null</c> when none is.</param>
    public sealed record NavigationDrawerCase(string Name, string Title, string? CurrentPath);

    /// <summary>The cases in page order.</summary>
    public static IReadOnlyList<NavigationDrawerCase> Cases { get; } =
    [
        new NavigationDrawerCase("open", "Open", CurrentPath: null),
        new NavigationDrawerCase("open-current-entry", "Open, current entry marked", NavigationDrawerFixtures.CurrentPath),
    ];

    /// <summary>The games of the game switcher.</summary>
    public static IReadOnlyList<GameSwitcherEntry> Games => GameSwitcherFixtures.Games;

    /// <summary>Builds the primary navigation links with the entry of <paramref name="currentPath"/> marked current.</summary>
    public static IReadOnlyList<SiteHeaderLink> LinksWithCurrent(string? currentPath) =>
    [
        new SiteHeaderLink("Items", "/cs2/", string.Equals(currentPath, "/cs2/", StringComparison.Ordinal)),
        new SiteHeaderLink("Indices", "/indices/", string.Equals(currentPath, "/indices/", StringComparison.Ordinal)),
        new SiteHeaderLink("Calculators", "/calculators/", string.Equals(currentPath, "/calculators/", StringComparison.Ordinal)),
        new SiteHeaderLink("Guides", "/guides/", string.Equals(currentPath, "/guides/", StringComparison.Ordinal)),
        new SiteHeaderLink("Glossary", "/glossary/", string.Equals(currentPath, "/glossary/", StringComparison.Ordinal)),
    ];
}
