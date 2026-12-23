using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Singleton implementation of <see cref="IItemImageUrlProvider"/>; reads <see cref="ItemImageOptions"/> once.</summary>
public sealed class ItemImageUrlProvider : IItemImageUrlProvider
{
    /// <summary>The path before the key in every Steam item picture address, on every Steam host.</summary>
    private const string SteamPicturePath = "/economy/image/";

    /// <summary>The folder of the pictures we drew ourselves (<c>infrastructure/drawn_item_pictures.py</c>): one file for every size.</summary>
    private const string DrawnPicturePath = "/images/drawn/";

    private const string DrawingPath = "/images/objects/";

    /// <summary>The widths our own drawings are stored in, smallest first.</summary>
    private static readonly int[] DrawingWidths = [256, 512];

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
        if (IsDrawn(imageKey))
        {
            return imageKey;
        }

        if (ItemDrawing.FileNameOf(imageKey) is { } drawing)
        {
            var stored = Array.Find(DrawingWidths, width => width >= widthPixels);
            return stored == 0 || !sizes.Contains(widthPixels) ? null : string.Create(CultureInfo.InvariantCulture, $"{DrawingPath}{drawing}-{stored}.webp");
        }

        if (string.IsNullOrWhiteSpace(imageKey) || options.Mode == ItemImageMode.Placeholder)
        {
            return null;
        }

        if (IsCard(imageKey))
        {
            return options.ScryfallSizeNames.TryGetValue(widthPixels, out var sizeName) ? CardUrl(imageKey, sizeName) : null;
        }

        if (StoredPictureFolder(imageKey) is { } folder)
        {
            return sizes.Contains(widthPixels) ? $"{StoredPictureModule.BasePath}{folder}/{imageKey[options.StoredPictures[folder].Length..]}.gif" : null;
        }

        if (options.WholePictureBaseUrls.Exists(beginning => imageKey.StartsWith(beginning, StringComparison.Ordinal)))
        {
            return sizes.Contains(widthPixels) ? imageKey : null;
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
            return $"{options.SteamBaseUrl}{encodedKey}/{width}fx{height}f";
        }

        var extension = format == ItemImageFormat.Avif ? "avif" : "webp";
        return $"{options.SelfHostedBasePath}{encodedKey}-{width}.{extension}";
    }

    /// <summary>Whether the picture is one of our own, which no size, format or image host applies to.</summary>
    internal static bool IsDrawn([NotNullWhen(true)] string? imageKey) => imageKey?.StartsWith(DrawnPicturePath, StringComparison.Ordinal) == true;

    public string? GetCardSourceSet(string? imageKey) =>
        imageKey is null || options.Mode == ItemImageMode.Placeholder || !IsCard(imageKey) || options.ScryfallWidths.Count == 0
            ? null
            : string.Join(", ", options.ScryfallWidths
                .OrderBy(size => size.Value)
                .Select(size => string.Create(CultureInfo.InvariantCulture, $"{CardUrl(imageKey, size.Key)} {size.Value}w")));

    public bool IsPixelPicture(string? imageKey) => imageKey is not null && StoredPictureFolder(imageKey) is not null;

    public bool IsSmallPicture(string? imageKey) => imageKey is not null
        && options.SmallPictureBaseUrls.Exists(beginning => imageKey.StartsWith(beginning, StringComparison.Ordinal));

    private string? StoredPictureFolder(string imageKey) =>
        options.StoredPictures.FirstOrDefault(stored => imageKey.StartsWith(stored.Value, StringComparison.Ordinal)).Key;

    private bool IsCard(string imageKey) => options.ScryfallBaseUrl.Length > 0 && imageKey.StartsWith(options.ScryfallBaseUrl, StringComparison.Ordinal);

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
