using System.Globalization;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Tests.Styles.Tokens;

/// <summary>The ink colour is readable on every item background, in both themes (WCAG AA for normal text).</summary>
public sealed partial class ItemTintContrastTests
{
    private const double MinimumContrast = 4.5;

    [Theory]
    [InlineData("[data-item-tint] {", 0xF5, 0xF5, 0xF7)]
    [InlineData("[data-theme=\"light\"] [data-item-tint] {", 0x1D, 0x1D, 0x1F)]
    public void Ink_is_readable_on_every_hue(string blockStart, int red, int green, int blue)
    {
        var css = File.ReadAllText(Path.Combine(RepositoryPaths.StylesDirectory(), "tokens", "item-tint.css"));
        var start = css.IndexOf("\n" + blockStart, StringComparison.Ordinal);
        Assert.True(start >= 0, $"No block {blockStart}");
        var values = NumberPattern().Matches(css[start..css.IndexOf('}', start)])
            .ToDictionary(match => match.Groups[1].Value, match => double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        var ink = Luminance(Linear(red / 255d), Linear(green / 255d), Linear(blue / 255d));

        foreach (var surface in new[] { "stage", "ground" })
        {
            for (var hue = 0; hue < 360; hue += 30)
            {
                var background = LuminanceOfOklch(values[$"tint-{surface}-lightness"], values[$"tint-{surface}-chroma"], hue);
                var contrast = (Math.Max(ink, background) + 0.05) / (Math.Min(ink, background) + 0.05);
                Assert.True(contrast >= MinimumContrast, $"{surface} at hue {hue}: {contrast:0.00}");
            }
        }
    }

    private static double LuminanceOfOklch(double lightness, double chroma, double hueDegrees)
    {
        var a = chroma * Math.Cos(hueDegrees * Math.PI / 180);
        var b = chroma * Math.Sin(hueDegrees * Math.PI / 180);
        var l = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        return Luminance(
            Math.Clamp(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s, 0, 1),
            Math.Clamp(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s, 0, 1),
            Math.Clamp(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s, 0, 1));
    }

    private static double Luminance(double red, double green, double blue) => 0.2126 * red + 0.7152 * green + 0.0722 * blue;

    private static double Linear(double channel) => channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);

    [GeneratedRegex(@"--([a-z-]+):\s*([0-9.]+);")]
    private static partial Regex NumberPattern();
}
