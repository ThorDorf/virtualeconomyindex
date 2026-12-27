namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>
/// Chooses one skin for every slot so that all prices together stay within a budget: as much of the colour as possible first, better
/// skins with the money that is left. It fills the slots one after the other and remembers the best choice for every part of the budget.
/// </summary>
public static class LoadoutChooser
{
    private const double Impossible = double.NegativeInfinity;
    private const int LeftOut = -1;

    /// <param name="offers">Every priced skin.</param>
    /// <param name="colour">One of the colours of the settings.</param>
    /// <param name="budget">In whole United States dollars.</param>
    /// <param name="keptSlugs">The skin a visitor chose, by slot; the rest makes room for it.</param>
    /// <param name="options">The slots and the weights.</param>
    /// <returns>One offer per slot in the order of the slots, null for a slot that is left out; or null when the budget is too small.</returns>
    public static IReadOnlyList<LoadoutOffer?>? Choose(
        IReadOnlyCollection<LoadoutOffer> offers,
        string colour,
        int budget,
        IReadOnlyDictionary<string, string> keptSlugs,
        LoadoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentNullException.ThrowIfNull(keptSlugs);
        ArgumentNullException.ThrowIfNull(options);

        var steps = options.BudgetSteps;
        var centsPerStep = budget * 100d / steps;

        // Rounded up, so that the sum of the real prices never passes the budget.
        int StepsOf(LoadoutOffer offer) => Math.Max(1, (int)Math.Ceiling(offer.Cents / centsPerStep));

        var best = new double[steps + 1];
        var choices = new List<(List<LoadoutOffer> Offers, int[] Picks)>();
        foreach (var slot in options.Slots)
        {
            var keptSlug = keptSlugs.GetValueOrDefault(slot.Key);
            List<LoadoutOffer> candidates = [.. offers.Where(offer =>
                offer.Skin.Slot == slot.Key && offer.Skin.Matches.ContainsKey(colour) && (keptSlug is null || offer.Skin.Slug == keptSlug))];
            var next = new double[steps + 1];
            var picks = new int[steps + 1];
            Array.Fill(picks, LeftOut);
            for (var money = 0; money <= steps; money++)
            {
                next[money] = slot.LeavingOutWeight is { } weight && keptSlug is null ? best[money] - weight : Impossible;
            }

            for (var index = 0; index < candidates.Count; index++)
            {
                var worth = WorthOf(candidates[index], colour, slot, options);
                var cost = StepsOf(candidates[index]);
                for (var money = cost; money <= steps; money++)
                {
                    if (best[money - cost] + worth > next[money])
                    {
                        next[money] = best[money - cost] + worth;
                        picks[money] = index;
                    }
                }
            }

            choices.Add((candidates, picks));
            best = next;
        }

        if (double.IsNegativeInfinity(best[steps]))
        {
            return null;
        }

        var chosen = new LoadoutOffer?[choices.Count];
        var left = steps;
        for (var position = choices.Count - 1; position >= 0; position--)
        {
            var (candidates, picks) = choices[position];
            if (picks[left] != LeftOut)
            {
                chosen[position] = candidates[picks[left]];
                left -= StepsOf(chosen[position]!);
            }
        }

        return chosen;
    }

    private static double WorthOf(LoadoutOffer offer, string colour, LoadoutSlotOptions slot, LoadoutOptions options)
    {
        var match = offer.Skin.Matches[colour];
        var price = (double)offer.Price;
        return match > 0 ? (options.MatchWeight * match) + (slot.PriceWeight * Math.Log10(price + 0.5)) : -options.PlainSkinPriceWeight * price;
    }
}
