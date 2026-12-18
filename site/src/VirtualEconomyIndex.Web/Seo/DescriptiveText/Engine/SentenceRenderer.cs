using System.Text;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>Replaces <c>{token}</c> placeholders in a phrasing with formatted values.</summary>
public static class SentenceRenderer
{
    /// <summary>
    /// The rendered sentence, or <c>null</c> when a token has no value or an empty value, so that a sentence is emitted
    /// only when its numbers exist (playbook section 3.4). Text in braces that is not a token name is kept as written.
    /// </summary>
    public static string? Render(string template, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);

        var builder = new StringBuilder(template.Length);
        var position = 0;
        while (position < template.Length)
        {
            var open = template.IndexOf('{', position);
            if (open < 0)
            {
                builder.Append(template, position, template.Length - position);
                break;
            }

            var close = template.IndexOf('}', open + 1);
            if (close < 0)
            {
                builder.Append(template, position, template.Length - position);
                break;
            }

            var token = template.Substring(open + 1, close - open - 1);
            if (!IsTokenName(token))
            {
                builder.Append(template, position, open + 1 - position);
                position = open + 1;
                continue;
            }

            if (!values.TryGetValue(token, out var value) || string.IsNullOrEmpty(value))
            {
                return null;
            }

            builder.Append(template, position, open - position);
            builder.Append(value);
            position = close + 1;
        }

        return builder.ToString();
    }

    private static bool IsTokenName(string token)
    {
        if (token.Length == 0 || !char.IsAsciiLetter(token[0]))
        {
            return false;
        }

        foreach (var character in token)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }
}
