namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One link card of the "Categories" section; <paramref name="ItemCountText"/> is null for a fixed card.</summary>
public sealed record GameHubCategoryCard(string Name, string Path, string? ItemCountText, string? ImageKey = null);
