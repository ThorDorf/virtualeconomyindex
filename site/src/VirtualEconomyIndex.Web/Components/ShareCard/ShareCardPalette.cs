using System.Globalization;

namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>
/// The dark item backgrounds of <c>Styles/tokens/item-tint.css</c> as hexadecimal colours, because an SVG picture has no
/// style sheet. <c>ShareCardPaletteTests</c> compares the numbers with that file.
/// </summary>
public static class ShareCardPalette
{
    public const string Ink = "#f5f5f7";
    public const string Gain = "#30d158";
    public const string Loss = "#ff6961";

    public const double StageLightness = 0.265;
    public const double StageChroma = 0.045;
    public const double GroundLightness = 0.34;
    public const double GroundChroma = 0.06;

    /// <summary>The bright ground of a picture of someone's own items, the same in both themes, and its ink.</summary>
    public const double BrightLightness = 0.84;
    public const double BrightChroma = 0.105;
    public const string BrightInk = "#17171a";

    private const double DegreesPerStep = 30;

    public static string Stage(int? hueStep) => ToHexadecimal(StageLightness, hueStep is null ? 0 : StageChroma, hueStep ?? 0);

    public static string Ground(int? hueStep) => ToHexadecimal(GroundLightness, hueStep is null ? 0 : GroundChroma, hueStep ?? 0);

    public static string Bright(int? hueStep) => ToHexadecimal(BrightLightness, hueStep is null ? 0 : BrightChroma, hueStep ?? 0);

    /// <summary>OKLCH to sRGB with the matrices of the CSS Color 4 specification.</summary>
    private static string ToHexadecimal(double lightness, double chroma, int hueStep)
    {
        var (sine, cosine) = Math.SinCos(hueStep * DegreesPerStep * Math.PI / 180);
        var a = chroma * cosine;
        var b = chroma * sine;
        var l = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"#{Channel(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s):x2}{Channel(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s):x2}{Channel(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s):x2}");
    }

    private static int Channel(double linear)
    {
        var value = Math.Clamp(linear, 0, 1);
        return (int)Math.Round(255 * (value <= 0.0031308 ? 12.92 * value : 1.055 * Math.Pow(value, 1 / 2.4) - 0.055));
    }
}
