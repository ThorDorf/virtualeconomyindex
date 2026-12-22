using SkiaSharp;
using Svg.Skia.TypefaceProviders;

namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>
/// The typeface of the site, from the two weights embedded in this assembly. The server's own fonts are never used, so a
/// picture looks the same on every machine.
/// </summary>
internal sealed class InterTypefaceProvider : ITypefaceProvider
{
    private const string ResourcePrefix = "VirtualEconomyIndex.Data.Imaging.Fonts.";

    private readonly SKTypeface medium = Load("Inter-Medium.ttf");
    private readonly SKTypeface semiBold = Load("Inter-SemiBold.ttf");

    public SKTypeface FromFamilyName(string fontFamily, SKFontStyleWeight fontWeight, SKFontStyleWidth fontWidth, SKFontStyleSlant fontStyle) =>
        fontWeight >= SKFontStyleWeight.SemiBold ? semiBold : medium;

    private static SKTypeface Load(string fileName)
    {
        using var stream = typeof(InterTypefaceProvider).Assembly.GetManifestResourceStream(ResourcePrefix + fileName)
            ?? throw new InvalidOperationException($"The font {fileName} is not embedded.");
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException($"The font {fileName} cannot be read.");
    }
}
