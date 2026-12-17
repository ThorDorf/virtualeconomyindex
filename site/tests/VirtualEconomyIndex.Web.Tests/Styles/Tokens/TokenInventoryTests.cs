namespace VirtualEconomyIndex.Web.Tests.Styles.Tokens;

/// <summary>Every token of design document section 2 exists, and every colour has a light value.</summary>
public sealed class TokenInventoryTests
{
    private static readonly string[] ColourTokens =
    [
        "canvas", "surface", "raised", "overlay",
        "ink", "ink-secondary", "ink-muted", "ink-disabled", "border", "border-strong",
        "accent", "accent-hover", "on-accent", "gain", "loss", "neutral", "warning", "information", "focus", "on-loss",
        "gain-tint", "loss-tint", "warning-tint", "accent-tint",
        "series-1", "series-2", "series-3", "series-4", "series-5", "series-6",
    ];

    /// <summary>Colour tokens that are defined as a reference to another token and so have no light value of their own.</summary>
    private static readonly string[] ReferenceColourTokens = ["--color-neutral", "--color-information"];

    private static readonly string[] TextSteps =
        ["caption", "label", "data", "body", "lead", "heading-4", "heading-3", "heading-2", "heading-1", "display"];

    private static readonly string[] OtherTokens =
    [
        "--spacing", "--font-sans", "--font-mono",
        "--radius-small", "--radius-medium", "--radius-full", "--border-width", "--shadow-raised", "--shadow-overlay",
        "--breakpoint-small", "--breakpoint-medium", "--breakpoint-large", "--breakpoint-wide",
        "--container-page", "--container-prose", "--container-form", "--container-rail",
        "--layer-sticky", "--layer-header", "--layer-anchor", "--layer-menu", "--layer-dialog", "--layer-toast", "--layer-consent",
        "--duration-fast", "--duration-base", "--duration-slow", "--ease-standard",
    ];

    private static readonly string[] RarityTokens =
    [
        "--color-rarity-consumer", "--color-rarity-industrial", "--color-rarity-mil-spec", "--color-rarity-restricted",
        "--color-rarity-classified", "--color-rarity-covert", "--color-rarity-extraordinary",
        "--color-quality-stattrak", "--color-quality-souvenir",
    ];

    private static IReadOnlyDictionary<string, string> Dark() =>
        TokenFileParser.ParseFile("tokens.css")[TokenFileParser.ThemeSelector];

    [Fact]
    public void Every_token_of_the_design_document_exists_in_tokens_css()
    {
        var dark = Dark();
        var expected = ColourTokens.Select(name => $"--color-{name}")
            .Concat(TextSteps.SelectMany(step => new[]
            {
                $"--text-{step}", $"--text-{step}--line-height", $"--text-{step}--font-weight",
            }))
            .Concat(OtherTokens)
            .ToList();

        var missing = expected.Where(name => !dark.ContainsKey(name)).ToList();

        Assert.True(missing.Count == 0, "Missing from tokens.css: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_colour_token_has_a_light_value()
    {
        var dark = Dark();
        var light = TokenFileParser.ParseFile("theme-light.css")[TokenFileParser.LightSelector];

        var withoutLight = dark.Keys
            .Where(name => name.StartsWith("--color-", StringComparison.Ordinal))
            .Where(name => name != "--color-*")
            .Where(name => !ReferenceColourTokens.Contains(name, StringComparer.Ordinal))
            .Where(name => !light.ContainsKey(name))
            .ToList();

        Assert.True(withoutLight.Count == 0, "No light value: " + string.Join(", ", withoutLight));
        Assert.Contains("--shadow-raised", light.Keys);
        Assert.Contains("--shadow-overlay", light.Keys);
    }

    [Fact]
    public void Reference_colour_tokens_point_at_their_source_token()
    {
        var dark = Dark();

        Assert.Equal("var(--color-ink-secondary)", dark["--color-neutral"]);
        Assert.Equal("var(--color-accent)", dark["--color-information"]);
    }

    [Fact]
    public void Blue_and_orange_palette_sets_four_tokens_in_each_block()
    {
        var palette = TokenFileParser.ParseFile("change-palette.css");
        string[] expected = ["--color-gain", "--color-loss", "--color-gain-tint", "--color-loss-tint"];

        foreach (var selector in new[]
        {
            TokenFileParser.BluePaletteDarkSelector,
            TokenFileParser.BluePaletteLightSelector,
            TokenFileParser.BluePaletteSystemSelector,
        })
        {
            Assert.Equal(expected.Order(StringComparer.Ordinal), palette[selector].Keys.Order(StringComparer.Ordinal));
        }

        Assert.Equal(palette[TokenFileParser.BluePaletteLightSelector], palette[TokenFileParser.BluePaletteSystemSelector]);
    }

    [Fact]
    public void Rarity_file_holds_the_nine_counter_strike_tokens()
    {
        var rarity = TokenFileParser.ParseFile("rarity-cs2.css")[":root"];

        Assert.Equal(RarityTokens.Order(StringComparer.Ordinal), rarity.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Light_theme_file_holds_only_the_light_block()
    {
        var parsed = TokenFileParser.ParseFile("theme-light.css");

        Assert.Equal([TokenFileParser.LightSelector], parsed.Keys);
    }
}
