namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One link card of the "Categories" section; <paramref name="ItemCountText"/> is null for a fixed card and <paramref name="TopItemText"/> names its most expensive item, where the game shows it.</summary>
public sealed record GameHubCategoryCard(string Name, string Path, string? ItemCountText, string? ImageKey = null, string? TopItemText = null);
