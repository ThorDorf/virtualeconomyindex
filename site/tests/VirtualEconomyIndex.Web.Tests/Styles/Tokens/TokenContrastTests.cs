using System.Globalization;

namespace VirtualEconomyIndex.Web.Tests.Styles.Tokens;

/// <summary>Contrast of the colour tokens, with the relative-luminance formula of WCAG 2.x.</summary>
public sealed class TokenContrastTests
{
    private static readonly string[] BackgroundNames = ["--color-canvas", "--color-surface", "--color-raised", "--color-overlay"];

    private static readonly string[] TextColourNames =
    [
        "--color-ink", "--color-ink-secondary", "--color-ink-muted", "--color-accent",
        "--color-gain", "--color-loss", "--color-warning",
    ];

    private static readonly string[] GraphicColourNames =
    [
        "--color-border-strong", "--color-focus",
        "--color-series-1", "--color-series-2", "--color-series-3", "--color-series-4", "--color-series-5", "--color-series-6",
    ];

    private static readonly (string Role, string Tint)[] RolesOnTint =
    [
        ("--color-gain", "--color-gain-tint"),
        ("--color-loss", "--color-loss-tint"),
        ("--color-warning", "--color-warning-tint"),
        ("--color-accent", "--color-accent-tint"),
    ];

    public static TheoryData<string> Themes => ["dark", "light", "blue-orange-dark", "blue-orange-light"];

    [Theory]
    [MemberData(nameof(Themes))]
    public void Text_colours_reach_4_point_5_on_every_background_layer(string theme)
    {
        var colours = ColoursOf(theme);
        AssertAll(TextColourNames, BackgroundNames, colours, 4.5);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Outline_and_series_colours_reach_3_on_every_background_layer(string theme)
    {
        var colours = ColoursOf(theme);
        AssertAll(GraphicColourNames, BackgroundNames, colours, 3.0);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Text_on_accent_reaches_4_point_5_on_accent_and_accent_hover(string theme)
    {
        var colours = ColoursOf(theme);
        AssertAll(["--color-on-accent"], ["--color-accent", "--color-accent-hover"], colours, 4.5);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Text_on_loss_fill_reaches_4_point_5(string theme)
    {
        var colours = ColoursOf(theme);
        AssertAll(["--color-on-loss"], ["--color-loss"], colours, 4.5);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Each_role_colour_reaches_4_point_5_on_its_tint(string theme)
    {
        var colours = ColoursOf(theme);
        foreach (var (role, tint) in RolesOnTint)
        {
            AssertAll([role], [tint], colours, 4.5);
        }
    }

    [Fact]
    public void Contrast_formula_matches_known_values()
    {
        Assert.Equal(21.0, Contrast("#000000", "#ffffff"), 2);
        Assert.Equal(1.0, Contrast("#777777", "#777777"), 2);
        Assert.Equal(16.02, Contrast("#e6edf3", "#0d1117"), 2);
    }

    private static void AssertAll(
        IEnumerable<string> foregroundNames,
        IEnumerable<string> backgroundNames,
        Dictionary<string, string> colours,
        double minimum)
    {
        var failures = new List<string>();
        foreach (var foregroundName in foregroundNames)
        {
            foreach (var backgroundName in backgroundNames)
            {
                var ratio = Contrast(colours[foregroundName], colours[backgroundName]);
                if (ratio < minimum)
                {
                    failures.Add($"{foregroundName} {colours[foregroundName]} on {backgroundName} {colours[backgroundName]} = {ratio:0.00}, needs {minimum:0.0}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>All colour tokens of a theme: dark values, overridden by the light block and the palette.</summary>
    private static Dictionary<string, string> ColoursOf(string theme)
    {
        var dark = TokenFileParser.ParseFile("tokens.css")[TokenFileParser.ThemeSelector];
        var light = TokenFileParser.ParseFile("theme-light.css")[TokenFileParser.LightSelector];
        var palette = TokenFileParser.ParseFile("change-palette.css");

        var colours = dark.Where(pair => pair.Key.StartsWith("--color-", StringComparison.Ordinal))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

        void Apply(IReadOnlyDictionary<string, string> overrides)
        {
            foreach (var (name, value) in overrides.Where(pair => pair.Key.StartsWith("--color-", StringComparison.Ordinal)))
            {
                colours[name] = value;
            }
        }

        if (theme is "light" or "blue-orange-light")
        {
            Apply(light);
        }

        if (theme == "blue-orange-dark")
        {
            Apply(palette[TokenFileParser.BluePaletteDarkSelector]);
        }

        if (theme == "blue-orange-light")
        {
            Apply(palette[TokenFileParser.BluePaletteLightSelector]);
        }

        // Resolve var(--other) references such as --color-neutral.
        foreach (var name in colours.Keys.ToList())
        {
            while (colours[name].StartsWith("var(", StringComparison.Ordinal))
            {
                colours[name] = colours[colours[name][4..^1].Trim()];
            }
        }

        return colours;
    }

    private static double Contrast(string firstHexadecimal, string secondHexadecimal)
    {
        var first = Luminance(firstHexadecimal);
        var second = Luminance(secondHexadecimal);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static double Luminance(string hexadecimal)
    {
        double Channel(int start)
        {
            var value = int.Parse(hexadecimal.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }
}
