namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// Reads the custom property declarations of the top-level rule blocks of a token file. Comments are ignored; blocks
/// inside <c>@media</c> are skipped (they repeat values that a top-level block already declares); the declaration
/// <c>--name: initial</c> that resets a Tailwind namespace is not a token.
/// </summary>
public static class TokenCssParser
{
    private const string InitialValue = "initial";
    private const string MediaRulePrefix = "@media";

    /// <summary>The blocks of <paramref name="css"/> in file order.</summary>
    public static IReadOnlyList<TokenCssBlock> Parse(string css)
    {
        ArgumentNullException.ThrowIfNull(css);

        var text = RemoveComments(css);
        var blocks = new List<TokenCssBlock>();
        var position = 0;
        while (position < text.Length)
        {
            var open = text.IndexOf('{', position);
            if (open < 0)
            {
                break;
            }

            var close = FindMatchingBrace(text, open);
            var selector = text[position..open].Trim();
            if (!selector.StartsWith(MediaRulePrefix, StringComparison.Ordinal))
            {
                blocks.Add(new TokenCssBlock(selector, ParseDeclarations(text[(open + 1)..close])));
            }

            position = close + 1;
        }

        return blocks;
    }

    private static string RemoveComments(string css)
    {
        var builder = new System.Text.StringBuilder(css.Length);
        var position = 0;
        while (position < css.Length)
        {
            var start = css.IndexOf("/*", position, StringComparison.Ordinal);
            if (start < 0)
            {
                builder.Append(css, position, css.Length - position);
                break;
            }

            builder.Append(css, position, start - position);
            var end = css.IndexOf("*/", start + 2, StringComparison.Ordinal);
            position = end < 0 ? css.Length : end + 2;
        }

        return builder.ToString();
    }

    private static int FindMatchingBrace(string text, int open)
    {
        var depth = 0;
        for (var index = open; index < text.Length; index++)
        {
            if (text[index] == '{')
            {
                depth++;
            }
            else if (text[index] == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return index;
                }
            }
        }

        throw new FormatException("A token file has a block that is never closed.");
    }

    private static Dictionary<string, string> ParseDeclarations(string body)
    {
        var declarations = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var declaration in body.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = declaration.IndexOf(':', StringComparison.Ordinal);
            if (colon <= 0)
            {
                continue;
            }

            var name = declaration[..colon].Trim();
            var value = declaration[(colon + 1)..].Trim();
            if (name.StartsWith("--", StringComparison.Ordinal) && !string.Equals(value, InitialValue, StringComparison.Ordinal))
            {
                declarations[name] = value;
            }
        }

        return declarations;
    }
}
