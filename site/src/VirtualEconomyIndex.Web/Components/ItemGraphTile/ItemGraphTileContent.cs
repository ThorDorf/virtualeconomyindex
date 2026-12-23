namespace VirtualEconomyIndex.Web.Components.ItemGraphTile;

/// <summary>What a tile shows about one item, or about a text that has an item or a line of its own. Everything but the name and the address may be missing.</summary>
/// <param name="Name">The item name, such as "AK-47 | Redline".</param>
/// <param name="Url">The item page, or null for a tile that leads nowhere, such as a sum.</param>
/// <param name="ImageKey">The catalogue's <c>icon_url</c>.</param>
/// <param name="TintHue">The stored background hue, 0 to 11.</param>
/// <param name="Price">The reference price in US dollars.</param>
/// <param name="ChangePercent">The change over the period of <paramref name="DailyCloses"/>.</param>
/// <param name="DailyCloses">The closes the graph draws, oldest first. Fewer than two draw no graph.</param>
/// <param name="Caption">Words in place of the price, such as "4 minute read"; null prints the price. The name is then the title of a text, a heading of level 3.</param>
public sealed record ItemGraphTileContent(
    string Name,
    string? Url,
    string? ImageKey = null,
    int? TintHue = null,
    decimal? Price = null,
    decimal? ChangePercent = null,
    IReadOnlyList<decimal>? DailyCloses = null,
    string? Caption = null)
{
    /// <summary>The value as text for something that is not priced in dollars, such as an index; it is printed instead of <see cref="Price"/>.</summary>
    public string? ValueText { get; init; }

    /// <summary>A quiet line below the name, such as the item that stands for a game. The name is then a heading of level 3.</summary>
    public string? Note { get; init; }
}
