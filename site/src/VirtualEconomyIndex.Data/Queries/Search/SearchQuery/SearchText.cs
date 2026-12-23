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
    private static readonly string[] FillerWords = ["and", "price", "prices", "skin", "skins", "stattrak"];

    /// <summary>Names players use that share too few letters with the title.</summary>
    private static readonly Dictionary<string, string[]> Nicknames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["deagle"] = ["desert", "eagle"],
    };

    public static SearchText Parse(string text)
    {
        var words = RemovePunctuation(text)
            .SelectMany(word => Nicknames.TryGetValue(word, out var names) ? names : [word])
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var meaningful = words.Where(word => !FillerWords.Contains(word, StringComparer.OrdinalIgnoreCase)).ToList();
        var kept = (meaningful.Count > 0 ? meaningful : words).Take(MaximumWords).ToList();
        return new SearchText(string.Join(' ', kept), kept);
    }

    /// <summary>The words of a text without the ignored punctuation.</summary>
    public static List<string> RemovePunctuation(string text) => IgnoredCharacters
        .Aggregate(text, (current, character) => current.Replace(character, string.Empty, StringComparison.Ordinal))
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .Where(word => !IgnoredWords.Contains(word, StringComparer.Ordinal))
        .ToList();

    /// <summary>The SQL expression that writes a column the way <see cref="Parse"/> writes the text.</summary>
    public static string NormalizedColumn(string column)
    {
        var ignored = IgnoredCharacters.Concat(IgnoredWords.Select(word => word + " "));
        return ignored.Aggregate(
            column,
            (expression, text) => $"REPLACE({expression}, '{text.Replace("'", "''", StringComparison.Ordinal)}', '')");
    }
}
