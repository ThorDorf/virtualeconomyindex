using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Components.ColourWall;

/// <summary>
/// The exact colour of an item, such as a dye, as a ground for text. A page prints it as an SVG <c>fill</c> attribute, because
/// the content security policy blocks style attributes.
/// </summary>
/// <param name="Hex">The colour as "#1e1e1e".</param>
/// <param name="IsMetallic">True when it is shown with a sheen.</param>
public sealed record ItemColour(string Hex, bool IsMetallic = false)
{
    /// <summary>Below this OKLCH chroma a colour counts as white, grey or black.</summary>
    private const double NeutralChroma = 0.035;

    /// <summary>Pure black and pure white are equally readable on a ground of this luminance; one of them always reaches 4.5 to 1.</summary>
    private const double MiddleLuminance = 0.17912878;

    /// <summary>The colour of an item, or null when it has none of its own.</summary>
    public static ItemColour? From(ItemColourAttributes? attributes) =>
        attributes?.ColourHex is { Length: 7 } hex ? new ItemColour(hex, attributes.IsMetallicColour) : null;

    /// <summary>"light" for white text, "dark" for black text: the value of <c>data-colour-ink</c>.</summary>
    public string Ink => Luminance > MiddleLuminance ? "dark" : "light";

    /// <summary>The relative luminance of WCAG, 0 to 1.</summary>
    public double Luminance
    {
        get
        {
            var (red, green, blue) = Linear();
            return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
        }
    }

    /// <summary>The place in a row of colours: around the colour circle from red, then white to black.</summary>
    public (bool IsNeutral, double Position) Order
    {
        get
        {
            var (red, green, blue) = Linear();
            var longCone = Math.Cbrt(0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue);
            var mediumCone = Math.Cbrt(0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue);
            var shortCone = Math.Cbrt(0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue);
            var a = 1.9779984951 * longCone - 2.4285922050 * mediumCone + 0.4505937099 * shortCone;
            var b = 0.0259040371 * longCone + 0.7827717662 * mediumCone - 0.8086757660 * shortCone;
            var hue = Math.Atan2(b, a) * 180 / Math.PI;
            return Math.Sqrt(a * a + b * b) < NeutralChroma ? (true, -Luminance) : (false, hue < 0 ? hue + 360 : hue);
        }
    }

    private (double Red, double Green, double Blue) Linear() => (Channel(1), Channel(3), Channel(5));

    private double Channel(int start)
    {
        var value = int.Parse(Hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
