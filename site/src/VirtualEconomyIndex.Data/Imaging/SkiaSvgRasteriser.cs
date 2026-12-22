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

    private readonly SemaphoreSlim turns = new(options.Value.MaximumConcurrentRenders);
    private readonly Lazy<InterTypefaceProvider> typefaces = new();

    public async Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken)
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
            return Render(svgDocument, widthPixels, heightPixels);
        }
        finally
        {
            turns.Release();
        }
    }

    public void Dispose() => turns.Dispose();

    private byte[] Render(string svgDocument, int widthPixels, int heightPixels)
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

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, PngQuality);
        return data.ToArray();
    }
}
