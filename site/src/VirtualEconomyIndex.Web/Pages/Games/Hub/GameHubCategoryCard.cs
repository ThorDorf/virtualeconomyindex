namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>One link card of the "Categories" section; <paramref name="ItemCountText"/> is null for a fixed card.</summary>
public sealed record GameHubCategoryCard(string Name, string Path, string? ItemCountText, string? ImageKey = null)
{
    /// <summary>The name of the most valuable item, or null when the hub does not show it.</summary>
    public string? TopItemName { get; init; }

    /// <summary>The price of that item, ready to print.</summary>
    public string? TopItemPriceText { get; init; }
}
