namespace VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

/// <summary>An item that can be offered, with its price.</summary>
public sealed record TradeOfferCandidate(int VariantIdentifier, decimal Price);

/// <summary>An offer: what the player would give and get.</summary>
public sealed record TradeOfferDraw(IReadOnlyList<TradeOfferCandidate> Given, IReadOnlyList<TradeOfferCandidate> Received);

/// <summary>
/// Draws the offers of one day: one item against two or three others of which one side is clearly worth more. The two sides
/// come closer from offer to offer. Neither the answer nor the side with the lone item gives a hint. The same items and the
/// same seed always give the same offers.
/// </summary>
public static class TradeOfferDrawing
{
    /// <summary>The rounds of a day, each with all its offers; a round that cannot be filled is left out.</summary>
    public static IReadOnlyList<IReadOnlyList<TradeOfferDraw>> Draw(IReadOnlyList<TradeOfferCandidate> candidates, ulong seed, TradeOfferOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(options);
        var used = new HashSet<int>();
        var rounds = new List<IReadOnlyList<TradeOfferDraw>>();
        for (var round = 0; round < options.RoundsPerDay; round++)
        {
            var offers = new List<TradeOfferDraw>(options.QuestionCount);
            for (var question = 0; question < options.QuestionCount; question++)
            {
                var random = DailyRounds.Mix(seed + (ulong)((round * options.QuestionCount) + question));
                var progress = options.QuestionCount == 1 ? 0m : (decimal)question / (options.QuestionCount - 1);
                var ratio = options.FirstValueRatio + ((options.LastValueRatio - options.FirstValueRatio) * progress);
                var isGood = Choose(random + 1, offers.Count(offer => Value(offer.Received) > Value(offer.Given)), offers.Count);
                var isLoneWorthMore = Choose(random + 2, offers.Count(offer => IsLoneWorthMore(offer)), offers.Count);
                if (DrawOffer(random, ratio, isLoneWorthMore) is not { } drawn)
                {
                    break;
                }

                var lone = new[] { drawn.Lone };
                offers.Add(isGood == isLoneWorthMore ? new TradeOfferDraw(drawn.Others, lone) : new TradeOfferDraw(lone, drawn.Others));
                used.UnionWith(drawn.Others.Append(drawn.Lone).Select(candidate => candidate.VariantIdentifier));
            }

            if (offers.Count == options.QuestionCount)
            {
                rounds.Add(offers);
            }
        }

        return rounds;

        // Yes or no by chance, until one of them has come as often as it may.
        bool Choose(ulong random, int yesCount, int count) =>
            yesCount < options.MaximumSameAnswers && (count - yesCount >= options.MaximumSameAnswers || (DailyRounds.Mix(random) & 1) == 0);

        (TradeOfferCandidate Lone, IReadOnlyList<TradeOfferCandidate> Others)? DrawOffer(ulong random, decimal ratio, bool isLoneWorthMore)
        {
            var free = candidates
                .Where(candidate => !used.Contains(candidate.VariantIdentifier))
                .OrderBy(candidate => DailyRounds.Mix(random ^ ((ulong)candidate.VariantIdentifier << 20)))
                .ToList();
            var otherCount = 2 + (int)(DailyRounds.Mix(random + 3) % (ulong)(options.MaximumItemsPerSide - 1));
            foreach (var lone in free.Where(candidate => candidate.Price >= options.MinimumSinglePrice))
            {
                var target = isLoneWorthMore ? lone.Price / ratio : lone.Price * ratio;
                if (FindOthers([.. free.Where(candidate => candidate != lone)], target, otherCount) is { } others)
                {
                    return (lone, others);
                }
            }

            return null;
        }

        IReadOnlyList<TradeOfferCandidate>? FindOthers(List<TradeOfferCandidate> free, decimal target, int count)
        {
            var smallest = target * options.MinimumShareOfSide;
            var tolerance = target * options.RatioTolerancePercent / 100m;
            var chosen = new List<TradeOfferCandidate>(count);
            var rest = target;
            for (var left = count; left > 1; left--)
            {
                // Leaves enough for the items that are still to come.
                var highest = rest - (smallest * (left - 1));
                if (free.Find(candidate => !chosen.Contains(candidate) && candidate.Price >= smallest && candidate.Price <= highest) is not { } next)
                {
                    return null;
                }

                chosen.Add(next);
                rest -= next.Price;
            }

            if (free.Find(candidate => !chosen.Contains(candidate) && candidate.Price >= smallest && Math.Abs(candidate.Price - rest) <= tolerance) is not { } last)
            {
                return null;
            }

            chosen.Add(last);
            return [.. chosen.OrderByDescending(candidate => candidate.Price)];
        }
    }

    private static bool IsLoneWorthMore(TradeOfferDraw offer) => offer.Given.Count == 1 == (Value(offer.Given) > Value(offer.Received));

    private static decimal Value(IReadOnlyList<TradeOfferCandidate> side) => side.Sum(candidate => candidate.Price);
}
