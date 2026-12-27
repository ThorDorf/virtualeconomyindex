using System.Collections.Concurrent;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>
/// What the picture of each page shows, kept when the page is made, because the picture is asked for on its own a moment later.
/// Only pages of the site come in, a few hundred of them with some hundred bytes each. After a restart it is empty:
/// <see cref="ShareCardModule"/> then makes the page once more.
/// </summary>
public sealed class PageShareCardStore(IItemImageUrlProvider imageUrls, ShareCardLinks links)
{
    /// <summary>More items than are shown, for a picture that cannot be read.</summary>
    private const int SpareTileCount = 3;

    private readonly ConcurrentDictionary<string, PageShareCard> cards = new(StringComparer.Ordinal);

    /// <summary>Keeps the card of the page and returns the address of its picture; null when no item has one.</summary>
    /// <param name="path">The canonical path of the page.</param>
    /// <param name="card">What it shows.</param>
    /// <param name="isWholePage">False for a filtered, sorted or further page of a list: the picture stays that of the first page.</param>
    public string? Keep(string path, PageShareCard card, bool isWholePage)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(card);
        var query = path.IndexOf('?', StringComparison.Ordinal);
        var pagePath = query < 0 ? path : path[..query];
        if (links.ForPage(pagePath) is not { } address)
        {
            return null;
        }

        var tiles = card.Tiles
            .Where(tile => imageUrls.HasPicture(tile.ImageKey))
            .DistinctBy(tile => tile.ImageKey)
            .Take(card.TileCount + SpareTileCount)
            .ToArray();
        if (tiles.Length == 0)
        {
            return null;
        }

        if (isWholePage)
        {
            cards[pagePath] = card with { Tiles = tiles };
        }

        return address;
    }

    public PageShareCard? Find(string pagePath) => cards.GetValueOrDefault(pagePath);
}
