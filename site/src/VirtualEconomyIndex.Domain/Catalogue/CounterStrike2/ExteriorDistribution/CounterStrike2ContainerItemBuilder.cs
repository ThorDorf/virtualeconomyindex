#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>One variant of an item in a case, with its attributes as they are stored and its price, if any.</summary>
public sealed record CounterStrike2ContainerVariant(int Identifier, string? AttributesJson, decimal? Price);

/// <summary>Turns an item of a case into the outcomes <see cref="CaseExpectedValueCalculator"/> prices.</summary>
public static class CounterStrike2ContainerItemBuilder
{
    /// <summary>
    /// The item with one outcome per exterior and StatTrak version, or <c>null</c> when its float range is not a valid range.
    /// StatTrak counts only for an item that has a StatTrak variant (gloves have none). An item without exteriors, such as a
    /// vanilla knife, has no wear to draw.
    /// </summary>
    public static ContainerItem? Build(
        int itemIdentifier,
        decimal? dropProbability,
        string? itemAttributesJson,
        IEnumerable<CounterStrike2ContainerVariant> variants,
        decimal statTrakProbability)
    {
        ArgumentNullException.ThrowIfNull(variants);

        var candidates = variants
            .Select(variant => (Variant: variant, Attributes: GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)))
            .Where(candidate => candidate.Attributes is { IsSouvenir: false })
            .ToList();
        var statTrakCount = candidates.Count(candidate => candidate.Attributes!.IsStatTrak);
        var itemStatTrakProbability = statTrakCount == 0 ? 0m : statTrakProbability;

        if (candidates.Count > 0 && candidates.All(candidate => candidate.Attributes!.Exterior is null))
        {
            var normalCount = candidates.Count - statTrakCount;
            return new ContainerItem(
                itemIdentifier,
                dropProbability,
                candidates
                    .Select(candidate => new ContainerOutcome(
                        candidate.Variant.Identifier,
                        candidate.Attributes!.IsStatTrak ? itemStatTrakProbability / statTrakCount : (1m - itemStatTrakProbability) / normalCount,
                        candidate.Variant.Price))
                    .ToList());
        }

        var itemAttributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(itemAttributesJson);
        var minimumFloat = itemAttributes?.MinimumFloat ?? 0m;
        var maximumFloat = itemAttributes?.MaximumFloat ?? 1m;
        if (minimumFloat < 0m || maximumFloat > 1m || minimumFloat >= maximumFloat)
        {
            return null;
        }

        return new ContainerItem(
            itemIdentifier,
            dropProbability,
            CounterStrike2OutcomeProbabilityBuilder
                .Build(minimumFloat, maximumFloat, itemStatTrakProbability, ExteriorDropBands.Default)
                .Select(outcome =>
                {
                    var match = candidates.FirstOrDefault(candidate =>
                        candidate.Attributes!.Exterior == outcome.Exterior && candidate.Attributes.IsStatTrak == outcome.IsStatTrak).Variant;
                    return new ContainerOutcome(match?.Identifier ?? 0, outcome.Probability, match?.Price);
                })
                .ToList());
    }
}
