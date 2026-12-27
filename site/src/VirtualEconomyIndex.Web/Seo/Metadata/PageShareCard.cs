namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>The picture of a link to a page that shows items: a few of them side by side, with the name of the page below.</summary>
/// <param name="Title">What the page is, in a few words, such as "AK-47 skins".</param>
/// <param name="Tiles">Items of the page, the best first. The first ones with a picture are shown.</param>
/// <param name="TileCount">How many of them are shown.</param>
public sealed record PageShareCard(string Title, IEnumerable<PageShareCardTile> Tiles, int TileCount = PageShareCard.DefaultTileCount)
{
    public const int DefaultTileCount = 3;
}

/// <summary>One item of a <see cref="PageShareCard"/>.</summary>
/// <param name="ImageKey">Its picture; an item without one is left out.</param>
/// <param name="Caption">The price or the change, as printed; null leaves it out.</param>
/// <param name="HasRisen">Draws an arrow up or down before the caption; null draws none.</param>
public sealed record PageShareCardTile(string? ImageKey, string? Caption = null, bool? HasRisen = null);
