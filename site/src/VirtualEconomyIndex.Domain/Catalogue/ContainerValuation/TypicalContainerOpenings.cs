#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>One thing that comes out of a container: a variant of an item and its price.</summary>
public sealed record ContainerFind(int ItemIdentifier, int VariantIdentifier, decimal Price);

/// <summary>
/// What a number of openings typically gives. The openings are divided over the tiers by their chance, and within a tier the
/// finds are taken at even steps through its outcomes from cheap to dear, so nothing depends on luck and the same prices give
/// the same finds. A tier whose chance is too small for the number of openings gives none.
/// </summary>
public static class TypicalContainerOpenings
{
    /// <summary>The finds of each tier, in the order of <paramref name="tiers"/>, the dearest first. A tier without prices has none.</summary>
    public static IReadOnlyList<IReadOnlyList<ContainerFind>> Find(IReadOnlyList<ContainerTier> tiers, int openings)
    {
        ArgumentNullException.ThrowIfNull(tiers);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(openings);

        var probabilityTotal = tiers.Sum(tier => tier.Probability);
        if (probabilityTotal == 0m)
        {
            return [.. tiers.Select(_ => Array.Empty<ContainerFind>())];
        }

        // Whole openings first; the rest go to the tiers that lost the largest part of one.
        var shares = tiers.Select(tier => tier.Probability / probabilityTotal * openings).ToList();
        var counts = shares.Select(share => (int)share).ToList();
        foreach (var index in Enumerable.Range(0, tiers.Count)
            .OrderByDescending(index => shares[index] - counts[index])
            .Take(openings - counts.Sum())
            .ToList())
        {
            counts[index]++;
        }

        return [.. tiers.Select((tier, index) => FindInTier(tier, counts[index]))];
    }

    /// <summary>The middle find of a tier: half of its openings give something dearer. <c>null</c> without a price.</summary>
    public static ContainerFind? Median(ContainerTier tier) => FindInTier(tier, 1).FirstOrDefault();

    private static List<ContainerFind> FindInTier(ContainerTier tier, int count)
    {
        ArgumentNullException.ThrowIfNull(tier);

        // Every item is as likely as the next; within an item the chance of an outcome without a price goes to the others.
        var outcomes = tier.Items
            .Select(item => (Item: item, Priced: item.Outcomes.Where(outcome => outcome is { Price: not null, Probability: > 0m }).ToList()))
            .Where(entry => entry.Priced.Count > 0)
            .SelectMany(entry => entry.Priced.Select(outcome => (
                Find: new ContainerFind(entry.Item.ItemIdentifier, outcome.VariantIdentifier, outcome.Price!.Value),
                Weight: outcome.Probability / entry.Priced.Sum(priced => priced.Probability))))
            .OrderBy(entry => entry.Find.Price)
            .ThenBy(entry => entry.Find.VariantIdentifier)
            .ToList();
        var finds = new List<ContainerFind>(count);
        if (outcomes.Count == 0)
        {
            return finds;
        }

        var weightTotal = outcomes.Sum(entry => entry.Weight);
        var index = 0;
        var passed = outcomes[0].Weight;
        for (var step = 0; step < count; step++)
        {
            var target = weightTotal * (step + 0.5m) / count;
            while (passed < target && index < outcomes.Count - 1)
            {
                index++;
                passed += outcomes[index].Weight;
            }

            finds.Add(outcomes[index].Find);
        }

        finds.Reverse();
        return finds;
    }
}
