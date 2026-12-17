using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Tests.Styles.Tokens;

/// <summary>
/// Reads custom property declarations per selector from the token files. Comments are removed first; a block
/// inside an at-rule (<c>@theme static</c>, <c>@media</c>) is reported under the at-rule prelude, then the selector.
/// </summary>
internal static partial class TokenFileParser
{
    public const string ThemeSelector = "@theme static";
    public const string LightSelector = "[data-theme=\"light\"]";
    public const string BluePaletteDarkSelector = "[data-change-palette=\"blue-orange\"]";
    public const string BluePaletteLightSelector = "[data-change-palette=\"blue-orange\"][data-theme=\"light\"]";
    public const string BluePaletteSystemSelector =
        "@media (prefers-color-scheme: light) > [data-change-palette=\"blue-orange\"][data-theme=\"system\"]";

    private static string TokensDirectory() => Path.Combine(RepositoryPaths.StylesDirectory(), "tokens");

    /// <summary>Property name to value for each selector of one token file.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ParseFile(string fileName) =>
        Parse(File.ReadAllText(Path.Combine(TokensDirectory(), fileName)));

    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Parse(string css)
    {
        var withoutComments = CommentPattern().Replace(css, string.Empty);
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var path = new List<string>();
        var buffer = new System.Text.StringBuilder();

        foreach (var character in withoutComments)
        {
            switch (character)
            {
                case '{':
                    path.Add(Normalise(buffer.ToString()));
                    buffer.Clear();
                    break;
                case '}':
                    ReadDeclarations(buffer.ToString(), path, result);
                    buffer.Clear();
                    path.RemoveAt(path.Count - 1);
                    break;
                default:
                    buffer.Append(character);
                    break;
            }
        }

        return result.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyDictionary<string, string>)pair.Value,
            StringComparer.Ordinal);
    }

    private static void ReadDeclarations(string text, List<string> path, Dictionary<string, Dictionary<string, string>> result)
    {
        var key = string.Join(" > ", path);
        foreach (var declaration in text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = declaration.IndexOf(':');
            if (colon < 0 || !declaration.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            if (!result.TryGetValue(key, out var properties))
            {
                properties = new Dictionary<string, string>(StringComparer.Ordinal);
                result[key] = properties;
            }

            properties[declaration[..colon].Trim()] = declaration[(colon + 1)..].Trim();
        }
    }

    private static string Normalise(string selector) => WhitespacePattern().Replace(selector.Trim(), " ");

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
