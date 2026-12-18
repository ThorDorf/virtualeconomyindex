namespace VirtualEconomyIndex.Web.Components.GameSwitcher;

/// <summary>One game in the switcher: the URL slug (URL-1, for example <c>cs2</c>) and the name shown to visitors.</summary>
/// <param name="Slug">The game slug; the game hub is at <c>/{slug}/</c>.</param>
/// <param name="Name">The name of the game as shown in the menu.</param>
public sealed record GameSwitcherEntry(string Slug, string Name);
