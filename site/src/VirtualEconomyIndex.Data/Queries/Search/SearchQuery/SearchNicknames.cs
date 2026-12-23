using Microsoft.Extensions.Options;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>Writes the nicknames in a typed text out in full, for each group of games that has them.</summary>
internal sealed class SearchNicknames
{
    private readonly List<GameGroup> _groups;

    public SearchNicknames(IOptions<SearchQueryOptions> options)
    {
        _groups = options.Value.Nicknames
            .Select(group => new GameGroup(
                group.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                group.Value.ToDictionary(entry => Key(SearchText.RemovePunctuation(entry.Key)), entry => entry.Value, StringComparer.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>One entry for each group of games in which the text holds a nickname.</summary>
    public IEnumerable<(IReadOnlyList<string> GameSlugs, SearchText Text)> WriteOut(string text, string? gameSlug)
    {
        var words = SearchText.RemovePunctuation(text);
        foreach (var group in _groups.Where(group => gameSlug is null || group.GameSlugs.Contains(gameSlug, StringComparer.Ordinal)))
        {
            if (WriteOut(words, group.Names) is { } written)
            {
                yield return (gameSlug is null ? group.GameSlugs : [gameSlug], SearchText.Parse(written));
            }
        }
    }

    /// <summary>The text with its nicknames written out, the longest first; null when it holds none.</summary>
    private static string? WriteOut(List<string> words, Dictionary<string, string> names)
    {
        var written = new List<string>();
        var isFound = false;
        for (var index = 0; index < words.Count;)
        {
            var length = Enumerable.Range(1, words.Count - index).LastOrDefault(count => names.ContainsKey(Key(words.GetRange(index, count))));
            isFound |= length > 0;
            written.Add(length > 0 ? names[Key(words.GetRange(index, length))] : words[index]);
            index += Math.Max(1, length);
        }

        return isFound ? string.Join(' ', written) : null;
    }

    private static string Key(IEnumerable<string> words) => string.Join(' ', words);

    private sealed record GameGroup(IReadOnlyList<string> GameSlugs, Dictionary<string, string> Names);
}
