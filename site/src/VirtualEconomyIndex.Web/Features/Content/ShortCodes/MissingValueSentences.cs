using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// Leaves out every sentence of a Markdown body that names a value the site does not have, so a text never reads "No data" in the
/// middle of a sentence. A paragraph or list entry without a sentence left goes with it, and so does the heading of a section
/// that has nothing left. Tables and code keep their form: a cell without a value says so.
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
        var section = new Section(Start: 0, Level: 0, HasLostText: false);
        foreach (var line in markdown.Split('\n'))
        {
            var isFence = line.TrimStart().StartsWith("```", StringComparison.Ordinal);
            var isProse = !isInsideCode && !isFence && !string.IsNullOrWhiteSpace(line) && !FixedFormPattern().IsMatch(line);
            if (!isProse || ListEntryPattern().IsMatch(line))
            {
                Flush();
            }

            if (!isInsideCode && HeadingPattern().Match(line) is { Success: true } heading)
            {
                var level = heading.Groups["level"].Length;
                DropEmptySection(level);
                section = new Section(kept.Count, level, HasLostText: false);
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
        DropEmptySection(nextLevel: 1);
        return string.Join('\n', kept);

        void Flush()
        {
            if (passage.Count > 0)
            {
                if (RemoveFromPassage(string.Join('\n', passage), isMissing) is { } text)
                {
                    kept.Add(text);
                }
                else
                {
                    section = section with { HasLostText = true };
                }
            }

            passage.Clear();
        }

        // A heading directly above a deeper one is the title of its subsections and stays.
        void DropEmptySection(int nextLevel)
        {
            if (section is { HasLostText: true, Level: > 0 } && nextLevel <= section.Level && kept.Skip(section.Start + 1).All(string.IsNullOrWhiteSpace))
            {
                kept.RemoveRange(section.Start, kept.Count - section.Start);
            }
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

    /// <param name="Start">Where the heading stands among the kept lines.</param>
    /// <param name="Level">The level of the heading; 0 for the text before the first one.</param>
    /// <param name="HasLostText">Whether a passage of it was left out completely.</param>
    private sealed record Section(int Start, int Level, bool HasLostText);

    [GeneratedRegex(@"^\s*(?<level>#+)\s", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex HeadingPattern();

    /// <summary>A table row or a heading.</summary>
    [GeneratedRegex(@"^\s*(\||#)", RegexOptions.CultureInvariant)]
    private static partial Regex FixedFormPattern();

    [GeneratedRegex(@"^\s*([-*+]|[0-9]+\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex ListEntryPattern();

    /// <summary>The white space after a full stop, question mark or exclamation mark, before the start of a sentence.</summary>
    [GeneratedRegex("(?<=[.!?][*_\")]{0,3})\\s+(?=[\\p{Lu}0-9*_\"(\\[\uE000])", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceEndPattern();
}
