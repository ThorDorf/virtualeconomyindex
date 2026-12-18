using VirtualEconomyIndex.Web.Components.GameSwitcher;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the GameSwitcher style guide entry (convention C5 of the DES task file).</summary>
public static class GameSwitcherFixtures
{
    /// <summary>The slug of the game the page belongs to in the current-game cases.</summary>
    public const string CurrentGameSlug = "cs2";

    /// <summary>The slug of the game with the longest name.</summary>
    public const string LongGameSlug = "old-school-runescape";

    /// <summary>The games listed in every case, in menu order.</summary>
    public static IReadOnlyList<GameSwitcherEntry> Games { get; } =
    [
        new("cs2", "Counter-Strike 2"),
        new("guild-wars-2", "Guild Wars 2"),
        new("eve-online", "EVE Online"),
        new("rust", "Rust"),
        new(LongGameSlug, "Old School RuneScape and RuneScape 3 Grand Exchange Items"),
    ];
}
