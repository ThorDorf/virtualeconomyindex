using System.Xml;
using Microsoft.Extensions.Options;
using SkiaSharp;
using Svg.Skia;

namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>
/// <see cref="ISvgRasteriser"/> with <c>Svg.Skia</c>. The native library and the fonts are loaded at the first picture, never
/// at start, so a server that cannot load them still serves every page.
/// </summary>
internal sealed class SkiaSvgRasteriser(IOptions<ShareCardOptions> options) : ISvgRasteriser, IDisposable
{
    private const int PngQuality = 100;

    /// <summary>No visible loss at the edges of an object on one flat colour.</summary>
    private const int JpegQuality = 88;

    private readonly SemaphoreSlim turns = new(options.Value.MaximumConcurrentRenders);
    private readonly Lazy<InterTypefaceProvider> typefaces = new();

    public Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken) =>
        RenderAsync(svgDocument, widthPixels, heightPixels, SKEncodedImageFormat.Png, PngQuality, cancellationToken);

    public Task<byte[]> RenderJpegAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken) =>
        RenderAsync(svgDocument, widthPixels, heightPixels, SKEncodedImageFormat.Jpeg, JpegQuality, cancellationToken);

    public void Dispose() => turns.Dispose();

    private async Task<byte[]> RenderAsync(string svgDocument, int widthPixels, int heightPixels, SKEncodedImageFormat format, int quality, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(svgDocument);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthPixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightPixels);

        if (!await turns.WaitAsync(TimeSpan.FromSeconds(options.Value.MaximumWaitSeconds), cancellationToken).ConfigureAwait(false))
        {
            throw new TimeoutException("Too many pictures are being drawn.");
        }

        try
        {
            return Render(svgDocument, widthPixels, heightPixels, format, quality);
        }
        finally
        {
            turns.Release();
        }
    }

    private byte[] Render(string svgDocument, int widthPixels, int heightPixels, SKEncodedImageFormat format, int quality)
    {
        using var svg = new SKSvg();
        svg.Settings.TypefaceProviders = [typefaces.Value];
        SKPicture? picture;
        try
        {
            picture = svg.FromSvg(svgDocument);
        }
        catch (XmlException exception)
        {
            throw new FormatException("The SVG document is not valid.", exception);
        }

        if (picture is null || picture.CullRect.Width <= 0 || picture.CullRect.Height <= 0)
        {
            throw new FormatException("The SVG document has no size.");
        }

        using var bitmap = new SKBitmap(widthPixels, heightPixels);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(widthPixels / picture.CullRect.Width, heightPixels / picture.CullRect.Height);
            canvas.DrawPicture(picture);
        }

        using var data = bitmap.Encode(format, quality);
        return data.ToArray();
    }
}
