using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

/// <summary>
/// Turns the contents of a container into the input of <see cref="CaseExpectedValueCalculator"/>, by the same rules as the
/// nightly <c>ContainerValuationJob</c>, and calculates against the cost the visitor asks about.
/// </summary>
public static class CaseExpectedValueCalculation
{
    /// <summary>The result, or null when the container has no published odds or no contents.</summary>
    public static CaseExpectedValueResult? Calculate(
        ContainerPageReadModel container,
        CounterStrike2ContainerAttributes attributes,
        decimal cost,
        decimal minimumPricedShare)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(attributes);

        var tiers = container.Tiers
            .Where(tier => tier.TierProbability is not null)
            .Select(tier => new ContainerTier(
                tier.TierProbability!.Value,
                tier.Items.Select(item => BuildItem(item, attributes.StatTrakProbability)).ToList()))
            .ToList();
        return tiers.Any(tier => tier.Items.Count > 0)
            ? CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput(tiers, cost, minimumPricedShare))
            : null;
    }

    private static ContainerItem BuildItem(ContainerPageItemReadModel item, decimal statTrakProbability)
    {
        var variants = item.Variants
            .Select(variant => (Variant: variant, Attributes: GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)))
            .Where(candidate => candidate.Attributes is { IsSouvenir: false })
            .ToList();

        // No importer sets a drop probability per item, so the items of a tier are equally likely (null).
        if (variants.Count > 0 && variants.All(candidate => candidate.Attributes!.Exterior is null))
        {
            return new ContainerItem(
                item.Identifier,
                null,
                variants.Select(candidate => new ContainerOutcome(candidate.Variant.Identifier, 1m / variants.Count, candidate.Variant.ReferencePriceAmount)).ToList());
        }

        var itemAttributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(item.AttributesJson);
        var minimumFloat = itemAttributes?.MinimumFloat ?? 0m;
        var maximumFloat = itemAttributes?.MaximumFloat ?? 1m;
        if (minimumFloat < 0m || maximumFloat > 1m || minimumFloat >= maximumFloat)
        {
            // A range that cannot be right leaves the item without a price instead of a wrong one.
            return new ContainerItem(item.Identifier, null, [new ContainerOutcome(0, 1m, null)]);
        }

        return new ContainerItem(
            item.Identifier,
            null,
            CounterStrike2OutcomeProbabilityBuilder
                .Build(minimumFloat, maximumFloat, statTrakProbability, ExteriorDropBands.Default)
                .Select(outcome =>
                {
                    var match = variants.FirstOrDefault(candidate =>
                        candidate.Attributes!.Exterior == outcome.Exterior && candidate.Attributes.IsStatTrak == outcome.IsStatTrak).Variant;
                    return new ContainerOutcome(match?.Identifier ?? 0, outcome.Probability, match?.ReferencePriceAmount);
                })
                .ToList());
    }
}
