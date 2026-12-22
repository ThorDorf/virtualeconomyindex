namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One link card of the "Categories" section; <paramref name="ItemCountText"/> is null for a fixed card,
/// <paramref name="DearestItemName"/> where the dearest item is not known.</summary>
public sealed record GameHubCategoryCard(string Name, string Path, string? ItemCountText, string? ImageKey = null, string? DearestItemName = null, string? DearestItemPrice = null);
