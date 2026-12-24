using SkiaSharp;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Loads the picture and saves it as PNG without its empty edges, because the sources differ in format and margin.</summary>
internal sealed class ItemPictureReader(IHttpClientFactory clients) : IItemPictureReader
{
    internal const string HttpClientName = "DistributionItemPictures";

    /// <summary>Steam gives a small picture unless a size stands behind the address.</summary>
    private const string SteamPicturePart = "/economy/image/";
    private const string SteamPictureSize = "/512fx512f";

    public async Task<ItemPicture?> ReadAsync(string? address, int side, int largestPixelStep, CancellationToken cancellationToken)
    {
        using var picture = await DownloadAsync(address, cancellationToken).ConfigureAwait(false) is { } bytes ? SKBitmap.Decode(bytes) : null;
        return picture is null ? null : CutOut(picture, side, largestPixelStep);
    }

    public async Task<byte[]?> DownloadAsync(string? address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        if (uri.AbsolutePath.Contains(SteamPicturePart, StringComparison.Ordinal))
        {
            uri = new Uri(uri.AbsoluteUri + SteamPictureSize);
        }

        using var client = clients.CreateClient(HttpClientName);
        try
        {
            var bytes = await client.GetByteArrayAsync(uri, cancellationToken).ConfigureAwait(false);
            return SKBitmap.DecodeBounds(bytes).IsEmpty ? null : bytes;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static ItemPicture? CutOut(SKBitmap picture, int side, int largestPixelStep)
    {
        var hasPixels = largestPixelStep > 0;
        var (left, top, right, bottom) = (picture.Width, picture.Height, -1, -1);
        for (var y = 0; y < picture.Height; y++)
        {
            for (var x = 0; x < picture.Width; x++)
            {
                if (picture.GetPixel(x, y).Alpha > 0)
                {
                    (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
                }
            }
        }

        if (right < 0)
        {
            return null;
        }

        using var part = new SKBitmap();
        picture.ExtractSubset(part, new SKRectI(left, top, right + 1, bottom + 1));
        var scale = (double)side / Math.Max(part.Width, part.Height);
        scale = hasPixels ? Math.Clamp(Math.Floor(scale), 1, largestPixelStep) : scale;
        var size = new SKImageInfo((int)(part.Width * scale), (int)(part.Height * scale));
        using var enlarged = part.Resize(size, hasPixels ? new SKSamplingOptions(SKFilterMode.Nearest) : new SKSamplingOptions(SKCubicResampler.Mitchell));
        using var encoded = enlarged.Encode(SKEncodedImageFormat.Png, 100);
        return new ItemPicture("data:image/png;base64," + Convert.ToBase64String(encoded.AsSpan()), size.Width, size.Height);
    }
}
