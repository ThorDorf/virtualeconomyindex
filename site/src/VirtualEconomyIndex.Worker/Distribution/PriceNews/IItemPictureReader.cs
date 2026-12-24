namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Reads the picture of an item from its source.</summary>
public interface IItemPictureReader
{
    /// <summary>
    /// The picture without its empty edges, made to fit the side; null when there is none, or when it is one of our own drawings.
    /// </summary>
    /// <param name="address">Where the source keeps it.</param>
    /// <param name="side">The longest side in the card.</param>
    /// <param name="largestPixelStep">How many times larger pixel art may become, in whole steps so that it stays sharp; 0 for other pictures.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<ItemPicture?> ReadAsync(string? address, int side, int largestPixelStep, CancellationToken cancellationToken);

    /// <summary>The file as the source gives it; null when there is none or it is no picture.</summary>
    Task<byte[]?> DownloadAsync(string? address, CancellationToken cancellationToken);
}

/// <param name="Address">The picture itself as a data address for an SVG.</param>
/// <param name="Width">Its width in the card.</param>
/// <param name="Height">Its height in the card.</param>
public sealed record ItemPicture(string Address, int Width, int Height);
