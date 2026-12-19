using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// Finds data short codes in a Markdown body and swaps them for private-use tokens (<c>\uE000{index}\uE001</c>) that
/// pass through the Markdown renderer unchanged. The index of a token is the position of its code in the list
/// <see cref="Scan"/> returns for the same text.
/// </summary>
public static partial class ShortCodeScanner
{
    /// <summary>Separates the name and the arguments inside a code.</summary>
    public const char ArgumentSeparator = ':';

    /// <summary>First character of a token.</summary>
    public const char TokenStart = '\uE000';

    /// <summary>Last character of a token.</summary>
    public const char TokenEnd = '\uE001';

    /// <summary>Every code of <paramref name="markdown"/>, in the order they appear.</summary>
    public static IReadOnlyList<ShortCodeInvocation> Scan(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var invocations = new List<ShortCodeInvocation>();
        foreach (Match match in ShortCodePattern().Matches(markdown))
        {
            var parts = match.Groups["content"].Value.Split(ArgumentSeparator).Select(part => part.Trim()).ToList();
            invocations.Add(new ShortCodeInvocation(parts[0], parts.Skip(1).ToList(), IsAloneOnItsLine(markdown, match)));
        }

        return invocations;
    }

    /// <summary>
    /// <paramref name="markdown"/> with each code replaced by the token of its index. Token characters already in the
    /// text are removed first, so every token in the result stands for a code.
    /// </summary>
    public static string ReplaceWithTokens(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var index = 0;
        return ShortCodePattern().Replace(RemoveTokenCharacters(markdown), _ => Token(index++));
    }

    /// <summary>The token that stands for the code at <paramref name="index"/>.</summary>
    public static string Token(int index) =>
        TokenStart + index.ToString(CultureInfo.InvariantCulture) + TokenEnd;

    /// <summary>Every token in <paramref name="text"/> replaced by what <paramref name="replacement"/> returns for its index.</summary>
    public static string ReplaceTokens(string text, Func<int, string> replacement)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(replacement);

        return TokenPattern().Replace(
            text,
            match => replacement(int.Parse(match.Groups["index"].Value, NumberStyles.None, CultureInfo.InvariantCulture)));
    }

    /// <summary>The index of the token when <paramref name="text"/>, without surrounding white space, is exactly one token.</summary>
    public static bool TryParseSingleToken(string text, out int index)
    {
        ArgumentNullException.ThrowIfNull(text);

        var match = TokenPattern().Match(text.Trim());
        if (match.Success && match.Length == text.Trim().Length)
        {
            index = int.Parse(match.Groups["index"].Value, NumberStyles.None, CultureInfo.InvariantCulture);
            return true;
        }

        index = -1;
        return false;
    }

    /// <summary><paramref name="text"/> without any token character.</summary>
    public static string RemoveTokenCharacters(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.IndexOfAny([TokenStart, TokenEnd]) < 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (character is not TokenStart and not TokenEnd)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static bool IsAloneOnItsLine(string markdown, Match match)
    {
        var lineStart = match.Index == 0 ? 0 : markdown.LastIndexOf('\n', match.Index - 1) + 1;
        var lineEnd = markdown.IndexOf('\n', match.Index + match.Length);
        if (lineEnd < 0)
        {
            lineEnd = markdown.Length;
        }

        var before = markdown[lineStart..match.Index];
        var after = markdown[(match.Index + match.Length)..lineEnd];
        return string.IsNullOrWhiteSpace(before) && string.IsNullOrWhiteSpace(after);
    }

    [GeneratedRegex(@"\{\{(?<content>[^{}\r\n]*)\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex ShortCodePattern();

    [GeneratedRegex("\uE000(?<index>[0-9]+)\uE001", RegexOptions.CultureInvariant)]
    private static partial Regex TokenPattern();
}
