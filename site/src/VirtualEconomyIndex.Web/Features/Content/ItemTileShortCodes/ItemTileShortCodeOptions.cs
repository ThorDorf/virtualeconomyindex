using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.ItemTileShortCodes;

/// <summary>The <c>Content:ItemTileShortCodes</c> configuration section (fragment <c>Configuration/Web.ContentItemTileShortCodes.json</c>).</summary>
public sealed class ItemTileShortCodeOptions
{
    public const string SectionName = "Content:ItemTileShortCodes";

    /// <summary>The largest number of tiles of one block. Each tile reads the history of its item.</summary>
    [Range(1, 24)]
    public int MaximumTileCount { get; set; } = 12;

    /// <summary>The fewest daily closes a tile draws as a graph. A line of a few days looks flat and says nothing.</summary>
    [Range(2, 90)]
    public int MinimumGraphDays { get; set; } = 7;
}
