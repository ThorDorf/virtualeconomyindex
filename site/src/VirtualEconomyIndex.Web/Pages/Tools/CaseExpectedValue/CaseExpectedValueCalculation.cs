using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

/// <summary>
/// Turns the contents of a container into the input of <see cref="CaseExpectedValueCalculator"/>, by the same odds as the
/// nightly <c>ContainerValuationJob</c> but with reference prices only, and calculates against the cost the visitor asks about.
/// </summary>
public static class CaseExpectedValueCalculation
{
    /// <summary>The result, or null when the container has no published odds or no contents.</summary>
    public static CaseExpectedValueResult? Calculate(
        ContainerPageReadModel container,
        CounterStrike2ContainerAttributes attributes,
        decimal cost,
        decimal minimumPricedShare,
        decimal minimumPricedTierShare)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(attributes);

        var tiers = BuildTiers(container, attributes);
        return tiers.Any(tier => tier.Items.Count > 0)
            ? CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput(tiers, cost, minimumPricedShare, minimumPricedTierShare))
            : null;
    }

    /// <summary>The tiers with published odds and the priced outcomes of their items, in the order of the container.</summary>
    public static IReadOnlyList<ContainerTier> BuildTiers(ContainerPageReadModel container, CounterStrike2ContainerAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(attributes);
        return [.. container.Tiers
            .Where(tier => tier.TierProbability is not null)
            .Select(tier => new ContainerTier(
                tier.TierProbability!.Value,
                tier.Items.Select(item => BuildItem(item, attributes.StatTrakProbability)).ToList()))];
    }

    // No importer sets a drop probability per item, so the items of a tier are equally likely (null). A float range that
    // cannot be right leaves the item without a price instead of a wrong one.
    private static ContainerItem BuildItem(ContainerPageItemReadModel item, decimal statTrakProbability) =>
        CounterStrike2ContainerItemBuilder.Build(
            item.Identifier,
            null,
            item.AttributesJson,
            item.Variants.Select(variant => new CounterStrike2ContainerVariant(variant.Identifier, variant.AttributesJson, variant.ReferencePriceAmount)),
            statTrakProbability)
        ?? new ContainerItem(item.Identifier, null, [new ContainerOutcome(0, 1m, null)]);
}
