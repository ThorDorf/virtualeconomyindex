using System.Globalization;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>The contrast ratio of the Web Content Accessibility Guidelines, from relative luminance.</summary>
public static class ContrastCalculator
{
    private const int HexadecimalLength = 6;
    private static readonly System.Buffers.SearchValues<char> HexadecimalDigits = System.Buffers.SearchValues.Create("0123456789abcdefABCDEF");

    /// <summary>The ratio, from 1 to 21, of two colours written <c>#rrggbb</c>; <c>null</c> when either is not in that form.</summary>
    public static double? Ratio(string firstColour, string secondColour)
    {
        var first = RelativeLuminance(firstColour);
        var second = RelativeLuminance(secondColour);
        if (first is null || second is null)
        {
            return null;
        }

        var lighter = Math.Max(first.Value, second.Value);
        var darker = Math.Min(first.Value, second.Value);
        return (lighter + 0.05) / (darker + 0.05);
    }

    /// <summary>True when <paramref name="value"/> is <c>#rrggbb</c>.</summary>
    public static bool IsHexadecimalColour(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Length == HexadecimalLength + 1
            && value[0] == '#'
            && value.AsSpan(1).IndexOfAnyExcept(HexadecimalDigits) < 0;
    }

    private static double? RelativeLuminance(string colour)
    {
        if (!IsHexadecimalColour(colour))
        {
            return null;
        }

        var red = Channel(colour, 1);
        var green = Channel(colour, 3);
        var blue = Channel(colour, 5);
        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }

    private static double Channel(string colour, int start)
    {
        var value = int.Parse(colour.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
