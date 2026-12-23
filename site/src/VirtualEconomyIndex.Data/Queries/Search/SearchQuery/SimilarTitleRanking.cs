#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Chooses the titles a misspelt text means. Each typed word is compared with each word of the title, so "kerambit" is
/// close to "Karambit" and not to "Sticker | Gambit". Only the closest titles are kept: nothing unrelated fills the page.
/// </summary>
internal static class SimilarTitleRanking
{
    private const double MinimumWordSimilarity = 0.6;

    /// <summary>People rarely mistype the first letter, so a word with another one must be closer ("deagle", "Eagle").</summary>
    private const double MinimumWordSimilarityWithOtherFirstLetter = 0.85;

    private const double MinimumScore = 0.6;
    private const double MaximumDistanceToBest = 0.05;

    public static List<SearchResultRow> Rank(IReadOnlyList<SearchResultRow> candidates, SearchText searchText)
    {
        var scored = candidates
            .Select(row => (Row: row, Score: Score(row, searchText.Words)))
            .Where(entry => entry.Score >= MinimumScore)
            .OrderByDescending(entry => entry.Score)
            .ToList();
        return scored
            .Where(entry => entry.Score >= scored[0].Score - MaximumDistanceToBest)
            .OrderByDescending(entry => Math.Round(entry.Score, 2))
            .ThenByDescending(entry => entry.Row.Weight)
            .Select(entry => entry.Row)
            .ToList();
    }

    /// <summary>The different pairs of neighbouring letters of a word, in lower case.</summary>
    public static IReadOnlyList<string> LetterPairs(string word)
    {
        var lower = word.ToLowerInvariant();
        return Enumerable.Range(0, Math.Max(0, lower.Length - 1)).Select(index => lower.Substring(index, 2)).Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>The similarity of the typed words, from 0 to 1, a long word counting for more than a short one.</summary>
    private static double Score(SearchResultRow row, IReadOnlyList<string> words)
    {
        var titleWords = SearchText.RemovePunctuation(row.Title);
        var otherWords = SearchText.RemovePunctuation(row.SearchText);
        var similarity = words.Sum(word => word.Length * WordSimilarity(word, titleWords, otherWords));
        return similarity / words.Sum(word => word.Length);
    }

    private static double WordSimilarity(string word, List<string> titleWords, List<string> otherWords)
    {
        if (titleWords.Concat(otherWords).Any(candidate => candidate.StartsWith(word, StringComparison.OrdinalIgnoreCase)))
        {
            return 1;
        }

        var best = 0.0;
        var pairs = LetterPairs(word);
        foreach (var candidate in titleWords)
        {
            var candidatePairs = LetterPairs(candidate);
            if (pairs.Count + candidatePairs.Count == 0)
            {
                continue;
            }

            var similarity = 2.0 * pairs.Intersect(candidatePairs, StringComparer.Ordinal).Count() / (pairs.Count + candidatePairs.Count);
            var minimum = char.ToLowerInvariant(word[0]) == char.ToLowerInvariant(candidate[0])
                ? MinimumWordSimilarity
                : MinimumWordSimilarityWithOtherFirstLetter;
            if (similarity >= minimum)
            {
                best = Math.Max(best, similarity);
            }
        }

        return best;
    }
}
