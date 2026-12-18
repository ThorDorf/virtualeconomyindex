using System.Runtime.InteropServices;
using SkiaSharp;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// Compares two PNG images pixel by pixel (design document section 10.2). A pixel differs when any channel (red, green,
/// blue or alpha) differs by more than <see cref="ChannelTolerance"/> of the full range; the images fail when their sizes
/// differ or when more than <see cref="DifferentPixelTolerance"/> of the pixels differ.
/// </summary>
public static class ImageComparer
{
    /// <summary>3 percent of a channel's range.</summary>
    public const double ChannelTolerance = 0.03;

    /// <summary>0.1 percent of the pixels.</summary>
    public const double DifferentPixelTolerance = 0.001;

    private const int BytesPerPixel = 4;
    private static readonly int ChannelLimit = (int)Math.Floor(byte.MaxValue * ChannelTolerance);

    public static ImageComparisonResult Compare(byte[] baselinePng, byte[] actualPng)
    {
        ArgumentNullException.ThrowIfNull(baselinePng);
        ArgumentNullException.ThrowIfNull(actualPng);

        using var baseline = Decode(baselinePng, "baseline");
        using var actual = Decode(actualPng, "actual");

        var width = Math.Max(baseline.Width, actual.Width);
        var height = Math.Max(baseline.Height, actual.Height);
        var sizesDiffer = baseline.Width != actual.Width || baseline.Height != actual.Height;

        var baselinePixels = baseline.GetPixelSpan();
        var actualPixels = actual.GetPixelSpan();
        var differencePixels = new byte[width * height * BytesPerPixel];
        long differentPixelCount = 0;

        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var target = ((row * width) + column) * BytesPerPixel;
                var insideBaseline = row < baseline.Height && column < baseline.Width;
                var insideActual = row < actual.Height && column < actual.Width;
                var differs = !insideBaseline || !insideActual;
                if (!differs)
                {
                    var baselineOffset = ((row * baseline.Width) + column) * BytesPerPixel;
                    var actualOffset = ((row * actual.Width) + column) * BytesPerPixel;
                    for (var channel = 0; channel < BytesPerPixel && !differs; channel++)
                    {
                        differs = Math.Abs(baselinePixels[baselineOffset + channel] - actualPixels[actualOffset + channel]) > ChannelLimit;
                    }

                    if (!differs)
                    {
                        // Faded baseline: grey value of the pixel blended three quarters towards white.
                        var grey = (baselinePixels[baselineOffset] + baselinePixels[baselineOffset + 1] + baselinePixels[baselineOffset + 2]) / 3;
                        var faded = (byte)(byte.MaxValue - ((byte.MaxValue - grey) / 4));
                        differencePixels[target] = faded;
                        differencePixels[target + 1] = faded;
                        differencePixels[target + 2] = faded;
                        differencePixels[target + 3] = byte.MaxValue;
                        continue;
                    }
                }

                differentPixelCount++;
                differencePixels[target] = byte.MaxValue;
                differencePixels[target + 1] = 0;
                differencePixels[target + 2] = 0;
                differencePixels[target + 3] = byte.MaxValue;
            }
        }

        long pixelCount = (long)width * height;
        var matches = !sizesDiffer && differentPixelCount <= pixelCount * DifferentPixelTolerance;
        var description = sizesDiffer
            ? $"The sizes differ: baseline {baseline.Width} by {baseline.Height}, actual {actual.Width} by {actual.Height}."
            : $"{differentPixelCount} of {pixelCount} pixels differ by more than {ChannelTolerance:P0} in a channel; at most {DifferentPixelTolerance:P1} may.";

        return new ImageComparisonResult(matches, sizesDiffer, differentPixelCount, pixelCount, description, EncodeDifference(differencePixels, width, height));
    }

    private static SKBitmap Decode(byte[] png, string name)
    {
        using var codec = SKCodec.Create(new MemoryStream(png))
            ?? throw new ArgumentException($"The {name} image is not a readable PNG.", name);
        var information = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        var bitmap = new SKBitmap(information);
        var result = codec.GetPixels(information, bitmap.GetPixels());
        if (result != SKCodecResult.Success)
        {
            bitmap.Dispose();
            throw new ArgumentException($"The {name} image could not be decoded: {result}.", name);
        }

        return bitmap;
    }

    private static byte[] EncodeDifference(byte[] pixels, int width, int height)
    {
        if (width == 0 || height == 0)
        {
            return [];
        }

        var information = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(information);
        Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
