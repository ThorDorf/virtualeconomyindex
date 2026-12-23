#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Chooses the titles a misspelt text means. Each typed word is compared with each word of the title, so "kerambit" is
/// close to "Karambit" and not to "Sticker | Gambit". Only the closest titles are kept: nothing unrelated fills the page.
/// </summary>
internal static class SimilarTitleRanking
{
    private const double MinimumWordSimilarity = 0.78;

    /// <summary>People rarely mistype the first letter, so a word with another one must be closer.</summary>
    private const double MinimumWordSimilarityWithOtherFirstLetter = 0.85;

    /// <summary>From this length a word may be the misspelt start of a longer one: a suggestion is wanted before the word is complete.</summary>
    private const int MinimumStartLength = 5;

    private const double MinimumScore = 0.7;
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
        var typed = word.ToLowerInvariant();
        foreach (var candidate in titleWords.Select(titleWord => titleWord.ToLowerInvariant()))
        {
            var similarity = Similarity(typed, candidate);
            if (typed.Length >= MinimumStartLength && candidate.Length > typed.Length)
            {
                similarity = Math.Max(similarity, Similarity(typed, candidate[..typed.Length]));
            }

            var minimum = typed[0] == candidate[0] ? MinimumWordSimilarity : MinimumWordSimilarityWithOtherFirstLetter;
            if (similarity >= minimum)
            {
                best = Math.Max(best, similarity);
            }
        }

        return best;
    }

    /// <summary>1 for equal words, less for each letter that must be added, removed, replaced or swapped with its neighbour.</summary>
    private static double Similarity(string first, string second)
    {
        var distances = new int[first.Length + 1, second.Length + 1];
        for (var row = 0; row <= first.Length; row++)
        {
            for (var column = 0; column <= second.Length; column++)
            {
                if (row == 0 || column == 0)
                {
                    distances[row, column] = row + column;
                    continue;
                }

                var isSame = first[row - 1] == second[column - 1];
                var distance = Math.Min(
                    Math.Min(distances[row - 1, column], distances[row, column - 1]) + 1,
                    distances[row - 1, column - 1] + (isSame ? 0 : 1));
                if (row > 1 && column > 1 && first[row - 1] == second[column - 2] && first[row - 2] == second[column - 1])
                {
                    distance = Math.Min(distance, distances[row - 2, column - 2] + 1);
                }

                distances[row, column] = distance;
            }
        }

        return 1.0 - ((double)distances[first.Length, second.Length] / Math.Max(first.Length, second.Length));
    }
}
