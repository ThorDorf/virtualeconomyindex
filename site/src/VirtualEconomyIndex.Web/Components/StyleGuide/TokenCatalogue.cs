namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// The design tokens as the style sheet declares them: read once from <c>Styles/tokens/</c> (<c>tokens.css</c>,
/// <c>theme-light.css</c>, <c>change-palette.css</c>, <c>rarity-cs2.css</c>), so the tokens page can never disagree with
/// the files. The style guide runs from the source tree in local development; when the files are not there the
/// catalogue is empty and <see cref="IsAvailable"/> is false.
/// </summary>
public sealed class TokenCatalogue
{
    /// <summary>The token folder below the content root.</summary>
    public const string RelativeFolder = "Styles/tokens";

    public const string DarkFileName = "tokens.css";
    public const string LightFileName = "theme-light.css";
    public const string ChangePaletteFileName = "change-palette.css";
    public const string RarityFileName = "rarity-cs2.css";

    /// <summary>The background layers in the order of the contrast figures: canvas, surface, raised, overlay.</summary>
    public static readonly IReadOnlyList<string> BackgroundLayerNames =
        ["--color-canvas", "--color-surface", "--color-raised", "--color-overlay"];

    private const string ColourPrefix = "--color-";
    private const string RarityPrefix = "--color-rarity-";
    private const string QualityPrefix = "--color-quality-";
    private const string SeriesPrefix = "--color-series-";
    private const string TintSuffix = "-tint";
    private const string TextPrefix = "--text-";
    private const string LineHeightSuffix = "--line-height";
    private const string WeightSuffix = "--font-weight";
    private const string LetterSpacingSuffix = "--letter-spacing";
    private const string RadiusPrefix = "--radius-";
    private const string ShadowPrefix = "--shadow-";
    private const string BorderWidthName = "--border-width";
    private const string SpacingName = "--spacing";
    private const string BlueOrangeSelector = "[data-change-palette=\"blue-orange\"]";
    private const string LightThemeSelector = "[data-theme=\"light\"]";

    private TokenCatalogue(
        bool isAvailable,
        string spacingUnit,
        IReadOnlyList<ColourToken> colours,
        IReadOnlyList<TypeScaleStep> typeScale,
        IReadOnlyList<RadiusToken> radii,
        IReadOnlyList<ShadowToken> shadows)
    {
        IsAvailable = isAvailable;
        SpacingUnit = spacingUnit;
        Colours = colours;
        TypeScale = typeScale;
        Radii = radii;
        Shadows = shadows;
    }

    /// <summary>False when the token files were not found.</summary>
    public bool IsAvailable { get; }

    /// <summary>The value of <c>--spacing</c>, for example <c>0.25rem</c>.</summary>
    public string SpacingUnit { get; }

    public IReadOnlyList<ColourToken> Colours { get; }

    public IReadOnlyList<TypeScaleStep> TypeScale { get; }

    public IReadOnlyList<RadiusToken> Radii { get; }

    public IReadOnlyList<ShadowToken> Shadows { get; }

    public IEnumerable<ColourToken> ColoursIn(ColourTokenGroup group) => Colours.Where(token => token.Group == group);

    /// <summary>Reads the four token files below <paramref name="contentRootPath"/>; an empty catalogue when <c>tokens.css</c> is missing.</summary>
    public static TokenCatalogue Load(string contentRootPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(contentRootPath);

        var folder = Path.Combine(contentRootPath, RelativeFolder);
        var darkPath = Path.Combine(folder, DarkFileName);
        if (!File.Exists(darkPath))
        {
            return new TokenCatalogue(false, string.Empty, [], [], [], []);
        }

        return FromCss(
            File.ReadAllText(darkPath),
            ReadOptional(Path.Combine(folder, LightFileName)),
            ReadOptional(Path.Combine(folder, ChangePaletteFileName)),
            ReadOptional(Path.Combine(folder, RarityFileName)));
    }

    /// <summary>Builds the catalogue from the text of the four token files.</summary>
    public static TokenCatalogue FromCss(string darkCss, string lightCss, string changePaletteCss, string rarityCss)
    {
        ArgumentNullException.ThrowIfNull(darkCss);
        ArgumentNullException.ThrowIfNull(lightCss);
        ArgumentNullException.ThrowIfNull(changePaletteCss);
        ArgumentNullException.ThrowIfNull(rarityCss);

        var dark = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var block in TokenCssParser.Parse(darkCss).Concat(TokenCssParser.Parse(rarityCss)))
        {
            Merge(dark, block.Declarations);
        }

        var light = new Dictionary<string, string>(dark, StringComparer.Ordinal);
        Merge(light, SelectBlock(lightCss, LightThemeSelector));

        var changeDark = new Dictionary<string, string>(dark, StringComparer.Ordinal);
        var changeDarkOverrides = SelectBlock(changePaletteCss, BlueOrangeSelector);
        Merge(changeDark, changeDarkOverrides);

        var changeLight = new Dictionary<string, string>(light, StringComparer.Ordinal);
        var changeLightOverrides = SelectBlock(changePaletteCss, BlueOrangeSelector + LightThemeSelector);
        Merge(changeLight, changeLightOverrides);

        var colours = new List<ColourToken>();
        foreach (var name in dark.Keys.Where(key => key.StartsWith(ColourPrefix, StringComparison.Ordinal)))
        {
            var changesWithPalette = changeDarkOverrides.ContainsKey(name) || changeLightOverrides.ContainsKey(name);
            colours.Add(new ColourToken(
                name,
                GroupOf(name),
                BuildValue(name, dark),
                BuildValue(name, light),
                changesWithPalette ? BuildValue(name, changeDark) : null,
                changesWithPalette ? BuildValue(name, changeLight) : null));
        }

        var typeScale = dark.Keys
            .Where(key => key.StartsWith(TextPrefix, StringComparison.Ordinal)
                && !key.EndsWith(LineHeightSuffix, StringComparison.Ordinal)
                && !key.EndsWith(WeightSuffix, StringComparison.Ordinal)
                && !key.EndsWith(LetterSpacingSuffix, StringComparison.Ordinal))
            .Select(key => new TypeScaleStep(
                key[TextPrefix.Length..],
                dark[key],
                dark.GetValueOrDefault(key + LineHeightSuffix, string.Empty),
                dark.GetValueOrDefault(key + WeightSuffix, string.Empty)))
            .ToList();

        var radii = dark
            .Where(pair => pair.Key.StartsWith(RadiusPrefix, StringComparison.Ordinal) || pair.Key == BorderWidthName)
            .Select(pair => new RadiusToken(pair.Key, pair.Value))
            .ToList();

        var shadows = dark
            .Where(pair => pair.Key.StartsWith(ShadowPrefix, StringComparison.Ordinal))
            .Select(pair => new ShadowToken(pair.Key, pair.Value, light[pair.Key]))
            .ToList();

        return new TokenCatalogue(true, dark.GetValueOrDefault(SpacingName, string.Empty), colours, typeScale, radii, shadows);
    }

    private static string ReadOptional(string path) => File.Exists(path) ? File.ReadAllText(path) : string.Empty;

    private static void Merge(Dictionary<string, string> target, IReadOnlyDictionary<string, string> source)
    {
        foreach (var pair in source)
        {
            target[pair.Key] = pair.Value;
        }
    }

    private static Dictionary<string, string> SelectBlock(string css, string selector)
    {
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var block in TokenCssParser.Parse(css).Where(candidate => string.Equals(candidate.Selector, selector, StringComparison.Ordinal)))
        {
            Merge(merged, block.Declarations);
        }

        return merged;
    }

    private static ColourTokenGroup GroupOf(string name)
    {
        if (BackgroundLayerNames.Contains(name))
        {
            return ColourTokenGroup.BackgroundLayer;
        }

        if (name.StartsWith(SeriesPrefix, StringComparison.Ordinal))
        {
            return ColourTokenGroup.Series;
        }

        if (name.StartsWith(RarityPrefix, StringComparison.Ordinal) || name.StartsWith(QualityPrefix, StringComparison.Ordinal))
        {
            return ColourTokenGroup.Rarity;
        }

        return name.EndsWith(TintSuffix, StringComparison.Ordinal) ? ColourTokenGroup.Tint : ColourTokenGroup.Foreground;
    }

    private static ColourValue BuildValue(string name, Dictionary<string, string> theme)
    {
        var value = Resolve(name, theme);
        var contrast = BackgroundLayerNames
            .Select(layer => ContrastCalculator.Ratio(value, Resolve(layer, theme)))
            .ToList();
        return new ColourValue(value, contrast);
    }

    /// <summary>Follows <c>var(--other)</c> references (for example <c>--color-neutral</c>) to the declared value.</summary>
    private static string Resolve(string name, Dictionary<string, string> theme)
    {
        var value = theme[name];
        for (var depth = 0; depth < theme.Count && value.StartsWith("var(", StringComparison.Ordinal) && value.EndsWith(')'); depth++)
        {
            var reference = value[4..^1].Trim();
            if (!theme.TryGetValue(reference, out var next))
            {
                break;
            }

            value = next;
        }

        return value;
    }
}
