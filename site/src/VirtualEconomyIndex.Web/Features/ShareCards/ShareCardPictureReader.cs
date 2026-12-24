using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>Reads the picture of an item for a share card: from our own server when it is kept there, else from its source.</summary>
public sealed class ShareCardPictureReader(IItemPictureReader pictures, StoredPictureStore storedPictures, IItemImageUrlProvider imageUrls, IOptions<ItemImageOptions> options)
{
    /// <summary>Pixel art is enlarged up to this many times, so that it is as large as the other pictures and stays sharp.</summary>
    private const int LargestPixelStep = 6;

    public async Task<ItemPicture?> ReadAsync(string? imageKey, int side, CancellationToken cancellationToken)
    {
        if (!imageUrls.HasPicture(imageKey))
        {
            return null;
        }

        var (folder, source) = options.Value.StoredPictures.FirstOrDefault(stored => imageKey!.StartsWith(stored.Value, StringComparison.Ordinal));
        if (folder is not null && int.TryParse(imageKey.AsSpan(source.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var identifier))
        {
            var (path, _) = await storedPictures.GetAsync(folder, identifier, cancellationToken);
            return path is null ? null : pictures.Read(await File.ReadAllBytesAsync(path, cancellationToken), side, LargestPixelStep);
        }

        // A key that is no address is the part of a Steam address after its folder.
        var address = imageKey!.StartsWith("https://", StringComparison.Ordinal) ? imageKey : options.Value.SteamBaseUrl + imageKey;
        return await pictures.ReadAsync(address, side, hasPixels: false, cancellationToken);
    }
}
