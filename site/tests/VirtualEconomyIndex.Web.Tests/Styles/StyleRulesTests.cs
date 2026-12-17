using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Tests.Styles;

/// <summary>
/// Principle 5 of the design document ("tokens only") and the component file naming rule, checked for every
/// CSS file under <c>Styles/</c> outside <c>Styles/tokens/</c>.
/// </summary>
public sealed partial class StyleRulesTests
{
    private const string GeneratedIndexFileName = "index.generated.css";

    [Fact]
    public void No_style_file_outside_tokens_contains_a_hexadecimal_colour()
    {
        var offending = FilesMatching(HexadecimalColourPattern());

        Assert.True(offending.Count == 0, Describe("hexadecimal colour", offending));
    }

    [Fact]
    public void No_style_file_outside_tokens_sets_a_pixel_font_size()
    {
        var offending = FilesMatching(PixelFontSizePattern());

        Assert.True(offending.Count == 0, Describe("font-size in px", offending));
    }

    [Fact]
    public void No_style_file_outside_tokens_uses_apply()
    {
        var offending = FilesMatching(ApplyPattern());

        Assert.True(offending.Count == 0, Describe("@apply", offending));
    }

    [Fact]
    public void Every_component_style_file_name_is_kebab_case()
    {
        var componentsDirectory = Path.Combine(RepositoryPaths.StylesDirectory(), "components");
        var offending = Directory.Exists(componentsDirectory)
            ? Directory.EnumerateFiles(componentsDirectory, "*", SearchOption.AllDirectories)
                .Where(path => !string.Equals(Path.GetFileName(path), GeneratedIndexFileName, StringComparison.Ordinal))
                .Where(path => !ComponentFileNamePattern().IsMatch(Path.GetFileName(path)))
                .Select(path => Path.GetRelativePath(RepositoryPaths.StylesDirectory(), path))
                .ToList()
            : [];

        Assert.True(offending.Count == 0, Describe("component file name that is not kebab case", offending));
    }

    private static List<string> FilesMatching(Regex pattern)
    {
        var stylesDirectory = RepositoryPaths.StylesDirectory();
        var tokensDirectory = Path.Combine(stylesDirectory, "tokens") + Path.DirectorySeparatorChar;

        return Directory.EnumerateFiles(stylesDirectory, "*.css", SearchOption.AllDirectories)
            .Where(path => !path.StartsWith(tokensDirectory, StringComparison.Ordinal))
            .Where(path => pattern.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(stylesDirectory, path))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static string Describe(string rule, IReadOnlyCollection<string> offending) =>
        $"Files with a {rule}: {string.Join(", ", offending)}";

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexadecimalColourPattern();

    [GeneratedRegex(@"font-size\s*:[^;}]*\d+(?:\.\d+)?px\b", RegexOptions.IgnoreCase)]
    private static partial Regex PixelFontSizePattern();

    [GeneratedRegex(@"@apply\b")]
    private static partial Regex ApplyPattern();

    [GeneratedRegex(@"^[a-z]+(-[a-z0-9]+)*\.css$")]
    private static partial Regex ComponentFileNamePattern();
}
