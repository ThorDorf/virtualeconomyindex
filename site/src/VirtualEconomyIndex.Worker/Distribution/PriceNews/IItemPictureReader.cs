namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Reads the picture of an item from its source.</summary>
public interface IItemPictureReader
{
    /// <summary>
    /// The picture without its empty edges, made to fit the side; null when there is none, or when it is one of our own drawings.
    /// </summary>
    /// <param name="address">Where the source keeps it.</param>
    /// <param name="side">The longest side in the card.</param>
    /// <param name="hasPixels">True for pixel art, which is enlarged by whole steps so that it stays sharp.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<ItemPicture?> ReadAsync(string? address, int side, bool hasPixels, CancellationToken cancellationToken);

    /// <summary>The same for a picture that is already here; null when it cannot be read or is empty.</summary>
    /// <param name="picture">The file as the source gave it.</param>
    /// <param name="side">The longest side in the card.</param>
    /// <param name="largestPixelStep">For pixel art, the most whole steps it is enlarged by; null for every other picture.</param>
    ItemPicture? Read(byte[] picture, int side, int? largestPixelStep);
}

/// <param name="Address">The picture itself as a data address for an SVG.</param>
/// <param name="Width">Its width in the card.</param>
/// <param name="Height">Its height in the card.</param>
public sealed record ItemPicture(string Address, int Width, int Height);
