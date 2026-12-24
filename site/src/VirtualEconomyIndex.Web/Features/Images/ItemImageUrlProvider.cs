using System.Globalization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Singleton implementation of <see cref="IItemImageUrlProvider"/>; reads <see cref="ItemImageOptions"/> once.</summary>
public sealed class ItemImageUrlProvider : IItemImageUrlProvider
{
    /// <summary>The path before the key in every Steam item picture address, on every Steam host.</summary>
    private const string SteamPicturePath = "/economy/image/";

    /// <summary>Ends an address whose host makes every size we ask for; the other whole pictures have one size.</summary>
    private const string LargestPicture = "?size=512";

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
        if (string.IsNullOrWhiteSpace(imageKey) || options.Mode == ItemImageMode.Placeholder
            || options.PictureEndingsOfUnknownItems.Exists(ending => imageKey.EndsWith(ending, StringComparison.Ordinal)))
        {
            return null;
        }

        if (IsCard(imageKey))
        {
            return options.ScryfallSizeNames.TryGetValue(widthPixels, out var sizeName) ? CardUrl(imageKey, sizeName) : null;
        }

        if (IsTcgPlayerPicture(imageKey))
        {
            return HasTcgPlayerPicture(imageKey) && options.TcgPlayerEndings.TryGetValue(widthPixels, out var ending) ? TcgPlayerUrl(imageKey, ending) : null;
        }

        if (StoredPictureFolder(imageKey) is { } folder)
        {
            return sizes.Contains(widthPixels) ? $"{StoredPictureModule.BasePath}{folder}/{imageKey[options.StoredPictures[folder].Length..]}.gif" : null;
        }

        if (options.WholePictureBaseUrls.Exists(beginning => imageKey.StartsWith(beginning, StringComparison.Ordinal)))
        {
            return !sizes.Contains(widthPixels) ? null
                : imageKey.EndsWith(LargestPicture, StringComparison.Ordinal) ? string.Create(CultureInfo.InvariantCulture, $"{imageKey[..^LargestPicture.Length]}?size={(HasSmallEnding(imageKey) ? sizes.Min() : widthPixels)}")
                : imageKey;
        }

        var key = sizes.Contains(widthPixels) ? GetKey(imageKey) : null;
        if (key is null)
        {
            return null;
        }

        var encodedKey = EncodePath(key);
        var width = widthPixels.ToString(CultureInfo.InvariantCulture);
        if (options.Mode == ItemImageMode.SteamHotLink)
        {
            // Height at 4 to 3.
            var height = (widthPixels * 3 / 4).ToString(CultureInfo.InvariantCulture);

            // The letter f fills up to the asked size with empty space. Many pictures are 256 pixels wide, so in the largest size
            // they would stand small in the middle: that size is asked for without it.
            return widthPixels == sizes.Max()
                ? $"{options.SteamBaseUrl}{encodedKey}/{width}x{height}"
                : $"{options.SteamBaseUrl}{encodedKey}/{width}fx{height}f";
        }

        var extension = format == ItemImageFormat.Avif ? "avif" : "webp";
        return $"{options.SelfHostedBasePath}{encodedKey}-{width}.{extension}";
    }

    public string? GetCardSourceSet(string? imageKey) =>
        imageKey is null || options.Mode == ItemImageMode.Placeholder ? null
        : IsCard(imageKey) ? SourceSet(options.ScryfallWidths, sizeName => CardUrl(imageKey, sizeName))
        : IsTcgPlayerPicture(imageKey) && HasTcgPlayerPicture(imageKey) ? SourceSet(options.TcgPlayerWidths, ending => TcgPlayerUrl(imageKey, ending))
        : null;

    private static string? SourceSet(Dictionary<string, int> widths, Func<string, string> addressOf) => widths.Count == 0
        ? null
        : string.Join(", ", widths
            .OrderBy(size => size.Value)
            .Select(size => string.Create(CultureInfo.InvariantCulture, $"{addressOf(size.Key)} {size.Value}w")));

    public bool IsAlwaysCard(string? imageKey) => imageKey is not null && IsCard(imageKey);

    public bool IsPixelPicture(string? imageKey) => imageKey is not null && StoredPictureFolder(imageKey) is not null;

    public bool IsSmallPicture(string? imageKey) => imageKey is not null
        && (HasSmallEnding(imageKey) || options.SmallPictureBaseUrls.Exists(beginning => imageKey.StartsWith(beginning, StringComparison.Ordinal)));

    private bool HasSmallEnding(string imageKey) => options.SmallPictureEndings.Exists(ending => imageKey.EndsWith(ending, StringComparison.Ordinal));

    private string? StoredPictureFolder(string imageKey) =>
        options.StoredPictures.FirstOrDefault(stored => imageKey.StartsWith(stored.Value, StringComparison.Ordinal)).Key;

    private bool IsCard(string imageKey) => options.ScryfallBaseUrl.Length > 0 && imageKey.StartsWith(options.ScryfallBaseUrl, StringComparison.Ordinal);

    private bool IsTcgPlayerPicture(string imageKey) => options.TcgPlayerBaseUrl.Length > 0
        && imageKey.StartsWith(options.TcgPlayerBaseUrl, StringComparison.Ordinal)
        && imageKey.EndsWith(options.TcgPlayerStoredEnding, StringComparison.Ordinal);

    private bool HasTcgPlayerPicture(string imageKey) =>
        !int.TryParse(imageKey.AsSpan()[options.TcgPlayerBaseUrl.Length..^options.TcgPlayerStoredEnding.Length], NumberStyles.None, CultureInfo.InvariantCulture, out var product)
        || !options.TcgPlayerProductsWithoutPicture.Contains(product);

    private string TcgPlayerUrl(string imageKey, string ending) => imageKey[..^options.TcgPlayerStoredEnding.Length] + ending;

    /// <summary>The stored address is {host}/{size}/front/7/1/{identifier}.jpg.</summary>
    private string CardUrl(string imageKey, string sizeName)
    {
        var path = imageKey[options.ScryfallBaseUrl.Length..];
        return options.ScryfallBaseUrl + sizeName + Path.ChangeExtension(path[path.IndexOf('/', StringComparison.Ordinal)..], options.ScryfallExtension);
    }

    /// <summary>
    /// The catalogue import stores the whole address, so a Steam address is cut back to its key. A picture on another host
    /// has no key: the content security policy does not allow that host, so the page shows the placeholder.
    /// </summary>
    internal static string? GetKey(string imageKey)
    {
        if (!imageKey.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return imageKey;
        }

        var start = imageKey.IndexOf(SteamPicturePath, StringComparison.Ordinal);
        return start < 0 ? null : imageKey[(start + SteamPicturePath.Length)..];
    }

    /// <summary>Encodes each path segment but keeps the slashes, because a key may be a path.</summary>
    private static string EncodePath(string imageKey) =>
        string.Join('/', imageKey.Split('/').Select(Uri.EscapeDataString));
}
