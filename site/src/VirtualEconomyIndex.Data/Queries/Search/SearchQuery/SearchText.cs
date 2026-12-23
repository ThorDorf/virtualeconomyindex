#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// What a visitor typed, in the form that is compared with the documents: without the punctuation people leave out, so
/// "ak47 redline" and "AK-47 | Redline" are the same text. <see cref="NormalizedColumn"/> does the same to a column.
/// </summary>
internal sealed record SearchText(string Value, IReadOnlyList<string> Words)
{
    internal const int MaximumWords = 8;

    /// <summary>Left out wherever they stand.</summary>
    private static readonly string[] IgnoredCharacters = ["-", "'", "\u2019", ".", ":", ",", "(", ")", "\u2122"];

    /// <summary>Left out where they stand alone between two words.</summary>
    private static readonly string[] IgnoredWords = ["\u2605", "|", "&", "//"];

    /// <summary>
    /// Left out of the typed text only, unless there is nothing else: titles write "Dreams &amp; Nightmares", and "kilowatt case
    /// price" means the page of the case.
    /// </summary>
    private static readonly string[] FillerWords = ["and", "price", "prices"];

    /// <summary>The different pairs of neighbouring letters in the words.</summary>
    public IReadOnlyList<string> LetterPairs { get; } = Words
        .SelectMany(word => Enumerable.Range(0, Math.Max(0, word.Length - 1)).Select(index => word.Substring(index, 2)))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToList();

    public static SearchText Parse(string text)
    {
        foreach (var character in IgnoredCharacters)
        {
            text = text.Replace(character, string.Empty, StringComparison.Ordinal);
        }

        var words = text
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !IgnoredWords.Contains(word, StringComparer.Ordinal))
            .ToList();

        var meaningful = words.Where(word => !FillerWords.Contains(word, StringComparer.OrdinalIgnoreCase)).ToList();
        var kept = (meaningful.Count > 0 ? meaningful : words).Take(MaximumWords).ToList();
        return new SearchText(string.Join(' ', kept), kept);
    }

    /// <summary>The SQL expression that writes a column the way <see cref="Parse"/> writes the text.</summary>
    public static string NormalizedColumn(string column)
    {
        var ignored = IgnoredCharacters.Concat(IgnoredWords.Select(word => word + " "));
        return ignored.Aggregate(
            column,
            (expression, text) => $"REPLACE({expression}, '{text.Replace("'", "''", StringComparison.Ordinal)}', '')");
    }
}
