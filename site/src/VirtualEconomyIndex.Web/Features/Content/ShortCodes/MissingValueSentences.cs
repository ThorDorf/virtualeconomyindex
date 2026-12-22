using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// Leaves out every sentence of a Markdown body that names a value the site does not have, so a text never reads "No data" in the
/// middle of a sentence. A paragraph or list entry without a sentence left goes with it. Tables, headings and code keep their
/// form: a cell without a value says so.
/// </summary>
public static partial class MissingValueSentences
{
    /// <param name="markdown">A body whose codes are tokens (<see cref="ShortCodeScanner.ReplaceWithTokens"/>).</param>
    /// <param name="isMissing">Whether the code at an index has no value.</param>
    public static string Remove(string markdown, Func<int, bool> isMissing)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(isMissing);

        var kept = new List<string>();
        var passage = new List<string>();
        var isInsideCode = false;
        foreach (var line in markdown.Split('\n'))
        {
            var isFence = line.TrimStart().StartsWith("```", StringComparison.Ordinal);
            var isProse = !isInsideCode && !isFence && !string.IsNullOrWhiteSpace(line) && !FixedFormPattern().IsMatch(line);
            if (!isProse || ListEntryPattern().IsMatch(line))
            {
                Flush();
            }

            if (isProse)
            {
                passage.Add(line);
            }
            else
            {
                kept.Add(line);
            }

            isInsideCode ^= isFence;
        }

        Flush();
        return string.Join('\n', kept);

        void Flush()
        {
            if (passage.Count > 0 && RemoveFromPassage(string.Join('\n', passage), isMissing) is { } text)
            {
                kept.Add(text);
            }

            passage.Clear();
        }
    }

    /// <summary>The paragraph or list entry without the sentences that miss a value, or null when none is left.</summary>
    private static string? RemoveFromPassage(string passage, Func<int, bool> isMissing)
    {
        if (!HasMissingValue(passage))
        {
            return passage;
        }

        var marker = ListEntryPattern().Match(passage).Value;
        var sentences = SentenceEndPattern().Split(passage[marker.Length..]).Where(sentence => !HasMissingValue(sentence)).ToList();
        return sentences.Count == 0 ? null : marker + string.Join(' ', sentences);

        bool HasMissingValue(string text)
        {
            var hasMissingValue = false;
            ShortCodeScanner.ReplaceTokens(text, index =>
            {
                hasMissingValue |= isMissing(index);
                return string.Empty;
            });
            return hasMissingValue;
        }
    }

    /// <summary>A table row or a heading.</summary>
    [GeneratedRegex(@"^\s*(\||#)", RegexOptions.CultureInvariant)]
    private static partial Regex FixedFormPattern();

    [GeneratedRegex(@"^\s*([-*+]|[0-9]+\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex ListEntryPattern();

    /// <summary>The white space after a full stop, question mark or exclamation mark, before the start of a sentence.</summary>
    [GeneratedRegex("(?<=[.!?][*_\")]{0,3})\\s+(?=[\\p{Lu}0-9*_\"(\\[\uE000])", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceEndPattern();
}
