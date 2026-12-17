using System.Globalization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Singleton implementation of <see cref="IItemImageUrlProvider"/>; reads <see cref="ItemImageOptions"/> once.</summary>
public sealed class ItemImageUrlProvider : IItemImageUrlProvider
{
    private readonly ItemImageOptions options;
    private readonly HashSet<int> sizes;

    public ItemImageUrlProvider(IOptions<ItemImageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.Value;
        sizes = [.. this.options.Sizes];
    }

    public ItemImageMode Mode => options.Mode;

    public string? GetUrl(string? imageKey, int widthPixels, ItemImageFormat format = ItemImageFormat.Default)
    {
        if (string.IsNullOrWhiteSpace(imageKey) || options.Mode == ItemImageMode.Placeholder || !sizes.Contains(widthPixels))
        {
            return null;
        }

        var encodedKey = EncodePath(imageKey);
        var width = widthPixels.ToString(CultureInfo.InvariantCulture);
        if (options.Mode == ItemImageMode.SteamHotLink)
        {
            // Height at 4 to 3.
            var height = (widthPixels * 3 / 4).ToString(CultureInfo.InvariantCulture);
            return $"{options.SteamBaseUrl}{encodedKey}/{width}fx{height}f";
        }

        var extension = format == ItemImageFormat.Avif ? "avif" : "webp";
        return $"{options.SelfHostedBasePath}{encodedKey}-{width}.{extension}";
    }

    /// <summary>Encodes each path segment but keeps the slashes, because a key may be a path.</summary>
    private static string EncodePath(string imageKey) =>
        string.Join('/', imageKey.Split('/').Select(Uri.EscapeDataString));
}
