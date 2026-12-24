namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>An item that can be asked, with its true price.</summary>
public sealed record OnePriceIsALieCandidate(int VariantIdentifier, string Group, decimal Price);

/// <summary>An item of a question with the price the question shows, which is the true one except for the lie.</summary>
public sealed record OnePriceIsALieDraw(OnePriceIsALieCandidate Candidate, decimal ShownPrice);

/// <summary>
/// Draws the rounds of one day: questions of some items, if possible all of different games, of which one gets a price that is
/// several times too high or too low. The lie comes closer to the truth from question to question. The same items and the same
/// seed always give the same rounds.
/// </summary>
public static class OnePriceIsALieDrawing
{
    /// <summary>The lies of two rounds differ a little, so that nobody learns the factors: at most a tenth up or down.</summary>
    private const int FactorSpreadPercent = 10;

    /// <summary>At most <paramref name="roundCount"/> rounds of exactly <paramref name="questionCount"/> questions; a round that cannot be filled is left out.</summary>
    public static IReadOnlyList<IReadOnlyList<IReadOnlyList<OnePriceIsALieDraw>>> Draw(
        IReadOnlyList<OnePriceIsALieCandidate> candidates,
        ulong seed,
        int roundCount,
        int questionCount,
        int choiceCount,
        decimal firstLieFactor,
        decimal lastLieFactor,
        int maximumLiesPerGroup)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var groups = candidates
            .GroupBy(candidate => candidate.Group)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new Queue<OnePriceIsALieCandidate>(group.OrderBy(candidate => DailyRounds.Mix(seed ^ ((ulong)candidate.VariantIdentifier << 20)))))
            .ToList();

        // A lie stays among the prices of its game: beyond them it would be seen without knowing the item.
        var limits = candidates
            .GroupBy(candidate => candidate.Group)
            .ToDictionary(group => group.Key, group => (Lowest: group.Min(candidate => candidate.Price), Highest: group.Max(candidate => candidate.Price)));
        var rounds = new List<IReadOnlyList<IReadOnlyList<OnePriceIsALieDraw>>>();
        for (var round = 0; round < roundCount; round++)
        {
            var questions = new List<IReadOnlyList<OnePriceIsALieDraw>>(questionCount);
            for (var question = 0; question < questionCount; question++)
            {
                var random = DailyRounds.Mix(seed + (ulong)((round * questionCount) + question));
                var progress = questionCount == 1 ? 0m : (decimal)question / (questionCount - 1);
                var liesOfGroup = questions.CountBy(drawn => drawn.Single(draw => draw.ShownPrice != draw.Candidate.Price).Candidate.Group).ToDictionary();
                if (DrawQuestion(random, liesOfGroup, firstLieFactor + ((lastLieFactor - firstLieFactor) * progress)) is not { } drawn)
                {
                    break;
                }

                questions.Add(drawn);
            }

            if (questions.Count == questionCount)
            {
                rounds.Add(questions);
            }
        }

        return rounds;

        List<OnePriceIsALieDraw>? DrawQuestion(ulong random, Dictionary<string, int> liesOfGroup, decimal factor)
        {
            var chosen = new List<OnePriceIsALieCandidate>(choiceCount);
            while (chosen.Count < choiceCount)
            {
                var filled = groups.Where(group => group.Count > 0).OrderBy(group => DailyRounds.Mix(random ^ (ulong)group.Peek().VariantIdentifier)).ToList();
                if (filled.Count == 0)
                {
                    return null;
                }

                chosen.AddRange(filled.Take(choiceCount - chosen.Count).Select(group => group.Dequeue()));
            }

            var spread = (int)(DailyRounds.Mix(random + 1) % ((2 * FactorSpreadPercent) + 1)) - FactorSpreadPercent;
            var lieFactor = factor * (100 + spread) / 100;
            var firstLie = (int)(DailyRounds.Mix(random + 2) % (ulong)choiceCount);
            var isHigherFirst = (DailyRounds.Mix(random + 3) & 1) == 0;
            for (var attempt = 0; attempt < choiceCount; attempt++)
            {
                var place = (firstLie + attempt) % choiceCount;
                if (liesOfGroup.GetValueOrDefault(chosen[place].Group) < maximumLiesPerGroup && LieAbout(chosen[place], lieFactor, isHigherFirst) is { } lie)
                {
                    return [.. chosen.Select((candidate, index) => new OnePriceIsALieDraw(candidate, index == place ? lie : candidate.Price))];
                }
            }

            return null;
        }

        decimal? LieAbout(OnePriceIsALieCandidate candidate, decimal factor, bool isHigherFirst)
        {
            var (lowest, highest) = limits[candidate.Group];
            var higher = Math.Round(candidate.Price * factor, 2);
            var lower = Math.Round(candidate.Price / factor, 2);
            return (isHigherFirst ? new[] { higher, lower } : [lower, higher])
                .Where(price => price >= lowest && price <= highest)
                .Select(price => (decimal?)price)
                .FirstOrDefault();
        }
    }
}
