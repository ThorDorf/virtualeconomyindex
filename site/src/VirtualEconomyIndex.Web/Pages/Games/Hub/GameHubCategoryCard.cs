namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// One link card of the "Categories" section; <paramref name="ItemCountText"/> and <paramref name="CategoryPath"/> are null for
/// a fixed card. A card without a picture names the most expensive item of its category and that item's price.
/// </summary>
public sealed record GameHubCategoryCard(
    string Name,
    string Path,
    string? ItemCountText,
    string? ImageKey = null,
    string? CategoryPath = null,
    string? DearestItemName = null,
    string? DearestPriceText = null);
