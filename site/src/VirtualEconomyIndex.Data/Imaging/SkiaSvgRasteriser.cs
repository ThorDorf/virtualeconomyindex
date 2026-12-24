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

    private const float ShadowDistance = 10;
    private const float ShadowBlur = 9;
    private static readonly SKColor ShadowColour = SKColors.Black.WithAlpha(71);

    private readonly SemaphoreSlim turns = new(options.Value.MaximumConcurrentRenders);
    private readonly Lazy<InterTypefaceProvider> typefaces = new();

    public Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken) =>
        RenderAsync(svgDocument, widthPixels, heightPixels, [], asJpeg: false, cancellationToken);

    public async Task<byte[]> RenderAsync(string svgDocument, int widthPixels, int heightPixels, IReadOnlyList<RasterPicture> pictures, bool asJpeg, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(svgDocument);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthPixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightPixels);
        ArgumentNullException.ThrowIfNull(pictures);

        if (!await turns.WaitAsync(TimeSpan.FromSeconds(options.Value.MaximumWaitSeconds), cancellationToken).ConfigureAwait(false))
        {
            throw new TimeoutException("Too many pictures are being drawn.");
        }

        try
        {
            return Render(svgDocument, widthPixels, heightPixels, pictures, asJpeg);
        }
        finally
        {
            turns.Release();
        }
    }

    public void Dispose() => turns.Dispose();

    /// <summary>A file that cannot be read, or that is empty, leaves its box empty.</summary>
    private static void Draw(SKCanvas canvas, RasterPicture picture)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(picture.File));
        using var bitmap = codec is null ? null : SKBitmap.Decode(codec, new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (bitmap is null || FindObject(bitmap) is not { IsEmpty: false } part)
        {
            return;
        }

        var scale = Math.Min(picture.Width / part.Width, picture.Height / part.Height);
        scale = picture.IsPixelArt && scale > 1 ? Math.Floor(scale) : scale;
        var (width, height) = (part.Width * scale, part.Height * scale);
        var (left, top) = (picture.Left + (picture.Width - width) / 2, picture.Top + (picture.Height - height) / 2);
        using var image = SKImage.FromBitmap(bitmap);
        using var shadow = SKImageFilter.CreateDropShadow(0, ShadowDistance, ShadowBlur, ShadowBlur, ShadowColour);
        using var paint = new SKPaint { ImageFilter = shadow, IsAntialias = true };
        canvas.DrawImage(
            image,
            SKRect.Create(part.Left, part.Top, part.Width, part.Height),
            SKRect.Create((float)left, (float)top, (float)width, (float)height),
            picture.IsPixelArt ? new SKSamplingOptions(SKFilterMode.Nearest)
                : scale < 1 ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
                : new SKSamplingOptions(SKCubicResampler.Mitchell),
            paint);
    }

    /// <summary>The part of the picture that is not transparent.</summary>
    private static SKRectI FindObject(SKBitmap bitmap)
    {
        const int BytesPerPixel = 4;
        const int AlphaByte = 3;
        var pixels = bitmap.GetPixelSpan();
        var (left, top, right, bottom) = (bitmap.Width, bitmap.Height, 0, 0);
        for (var y = 0; y < bitmap.Height; y++)
        {
            var row = pixels.Slice(y * bitmap.RowBytes, bitmap.Width * BytesPerPixel);
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (row[x * BytesPerPixel + AlphaByte] > 0)
                {
                    (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x + 1), y + 1);
                }
            }
        }

        return right == 0 ? SKRectI.Empty : new SKRectI(left, top, right, bottom);
    }

    private byte[] Render(string svgDocument, int widthPixels, int heightPixels, IReadOnlyList<RasterPicture> pictures, bool asJpeg)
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
            canvas.ResetMatrix();
            foreach (var item in pictures)
            {
                Draw(canvas, item);
            }
        }

        using var data = asJpeg ? bitmap.Encode(SKEncodedImageFormat.Jpeg, JpegQuality) : bitmap.Encode(SKEncodedImageFormat.Png, PngQuality);
        return data.ToArray();
    }
}
