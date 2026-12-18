namespace VirtualEconomyIndex.Web.Components.GameSwitcher;

/// <summary>The values the GameSwitcher markup is written from; every value is resolved by <see cref="GameSwitcherViewComponent"/>.</summary>
/// <param name="SummaryLabel">The text of the menu trigger: the current game's name or "All games".</param>
/// <param name="Items">The links of the menu: all games first, then one link per game in the order given.</param>
public sealed record GameSwitcherViewModel(string SummaryLabel, IReadOnlyList<GameSwitcherItem> Items);
