namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>
/// Turns the inputs of one game into scores. Percentiles are taken within the game and page type. An item's inputs are the sums
/// over its variants and the median price of its default variant; a container's are those of its own item.
/// </summary>
public static class DemandScoreCalculator
{
    public static DemandScoreGameResult Calculate(DemandScoreGameInputs inputs, DemandScoreJobOptions options, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(options);

        var rows = new List<DemandScoreRow>();
        var withoutVolume = 0;

        var variantEntities = inputs.Variants
            .Where(variant => variant.ContainerIdentifier is null)
            .Select(variant => new Entity(
                variant.VariantIdentifier, variant.TradingVolume, variant.ListingCount, variant.MedianPrice, IsRecent(variant.ReleasedOn)))
            .ToList();
        withoutVolume += Score("Variant", variantEntities, options, rows);

        var priceByVariant = inputs.Variants.ToDictionary(variant => variant.VariantIdentifier, variant => variant.MedianPrice);
        var itemGroups = inputs.Variants.GroupBy(variant => variant.ItemIdentifier).ToList();

        var itemEntities = new List<Entity>();
        var containerEntities = new List<Entity>();
        foreach (var group in itemGroups)
        {
            var first = group.First();
            var defaultPrice = first.DefaultVariantIdentifier is { } defaultIdentifier && priceByVariant.TryGetValue(defaultIdentifier, out var price)
                ? price
                : 0m;
            var entity = new Entity(
                first.ContainerIdentifier ?? group.Key,
                group.Sum(variant => variant.TradingVolume),
                group.Sum(variant => variant.ListingCount),
                defaultPrice,
                IsRecent(first.ReleasedOn));
            (first.ContainerIdentifier is null ? itemEntities : containerEntities).Add(entity);
        }

        withoutVolume += Score("Item", itemEntities, options, rows);
        withoutVolume += Score("Container", containerEntities, options, rows);

        var ordered = rows.Select(row => row.Score).Order().ToArray();
        return new DemandScoreGameResult(rows, withoutVolume, Nearest(ordered, 0.50m), Nearest(ordered, 0.90m));

        bool IsRecent(DateOnly? releasedOn) => DemandScoreFormula.IsRecent(releasedOn, today, options.RecencyDays);
    }

    /// <summary>The nearest-rank percentile of an ascending array; zero when it is empty.</summary>
    internal static decimal Nearest(decimal[] ascending, decimal fraction)
    {
        if (ascending.Length == 0)
        {
            return 0m;
        }

        var rank = (int)Math.Ceiling(fraction * ascending.Length);
        return ascending[Math.Clamp(rank, 1, ascending.Length) - 1];
    }

    private static int Score(string pageType, List<Entity> entities, DemandScoreJobOptions options, List<DemandScoreRow> rows)
    {
        if (entities.Count == 0)
        {
            return 0;
        }

        var volume = DemandScoreFormula.PercentileRanks(entities.ToDictionary(entity => entity.Identifier, entity => entity.TradingVolume));
        var listings = DemandScoreFormula.PercentileRanks(entities.ToDictionary(entity => entity.Identifier, entity => entity.ListingCount));
        var prices = DemandScoreFormula.PercentileRanks(entities.ToDictionary(entity => entity.Identifier, entity => entity.MedianPrice));
        var tier = options.EntryTiers[pageType];
        foreach (var entity in entities)
        {
            var score = DemandScoreFormula.Calculate(volume[entity.Identifier], listings[entity.Identifier], prices[entity.Identifier], entity.IsRecent, options.Weights);
            rows.Add(new DemandScoreRow(pageType, entity.Identifier, score, ReleasePriority(tier, score)));
        }

        return entities.Count(entity => entity.TradingVolume <= 0m);
    }

    /// <summary>Tier × 1,000,000 plus the score × 1,000,000, rounded.</summary>
    internal static int ReleasePriority(int tier, decimal score) =>
        checked((tier * 1_000_000) + (int)Math.Round(score * 1_000_000m, 0, MidpointRounding.AwayFromZero));

    private sealed record Entity(int Identifier, decimal TradingVolume, decimal ListingCount, decimal MedianPrice, bool IsRecent);
}
