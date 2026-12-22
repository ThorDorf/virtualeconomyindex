using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>Why a container got no row today; counted by <see cref="ContainerValuationJob"/> as "skipped for missing prices".</summary>
public enum ContainerValuationSkipReason
{
    NoReferencePrice,
    NoOdds,
    NoContents,
    InvalidFloatRange,
    BelowMinimumPricedShare,
    ReturnRatioOutOfRange,
}

/// <summary>The outcome for one container: a row, or the reason there is none.</summary>
public sealed record ContainerValuationOutcome(ContainerValuationRow? Row, ContainerValuationSkipReason? SkipReason);

/// <summary>
/// Turns what <see cref="IContainerValuationStore"/> read into rows (task ING-034, steps 2 to 4). The prices are resolved here;
/// the probabilities and the expected value are calls of <see cref="CounterStrike2OutcomeProbabilityBuilder"/> and
/// <see cref="CaseExpectedValueCalculator"/> (rule 10).
/// </summary>
public sealed class ContainerValuationBuilder(ContainerValuationJobOptions options)
{
    /// <summary>
    /// <c>return_ratio</c> is <c>DECIMAL(8,4)</c> (data model section 2.1); a larger value cannot be stored. This is the column's
    /// limit, not a business threshold.
    /// </summary>
    private const decimal LargestStoredReturnRatio = 9999.9999m;

    public IReadOnlyList<ContainerValuationOutcome> Build(
        ContainerValuationInput input,
        DateOnly today,
        DateTime calculatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(input);

        var variantsByItem = input.Variants.ToLookup(variant => variant.ItemIdentifier);
        var pricesByVariant = input.Variants.ToDictionary(variant => variant.VariantIdentifier, variant => ResolvePrice(variant, today));
        var contentsByContainer = input.Contents.ToLookup(content => content.ContainerIdentifier);
        var oddsByContainer = input.RarityOdds.ToLookup(odds => odds.ContainerIdentifier);

        var outcomes = new List<ContainerValuationOutcome>(input.Containers.Count);
        foreach (var container in input.Containers.OrderBy(candidate => candidate.ContainerIdentifier))
        {
            outcomes.Add(BuildContainer(
                container,
                [.. contentsByContainer[container.ContainerIdentifier]],
                [.. oddsByContainer[container.ContainerIdentifier]],
                variantsByItem,
                pricesByVariant,
                today,
                calculatedAtUtc));
        }

        return outcomes;
    }

    /// <summary>The reference price, else the newest daily close at most <c>MaximumCloseAgeDays</c> old, else null.</summary>
    internal decimal? ResolvePrice(ContainerValuationVariant variant, DateOnly today)
    {
        if (variant.ReferencePrice is { } referencePrice)
        {
            return referencePrice;
        }

        if (variant.ClosePrice is { } closePrice && variant.CloseDate is { } closeDate
            && closeDate >= today.AddDays(-options.MaximumCloseAgeDays))
        {
            return closePrice;
        }

        return null;
    }

    private ContainerValuationOutcome BuildContainer(
        ContainerValuationContainer container,
        IReadOnlyList<ContainerValuationContent> contents,
        IReadOnlyList<ContainerValuationRarityOdds> odds,
        ILookup<int, ContainerValuationVariant> variantsByItem,
        Dictionary<int, decimal?> pricesByVariant,
        DateOnly today,
        DateTime calculatedAtUtc)
    {
        if (ReferencePriceOf(container, variantsByItem) is not { } ownReferencePrice)
        {
            return Skip(ContainerValuationSkipReason.NoReferencePrice);
        }

        if (odds.Count == 0)
        {
            return Skip(ContainerValuationSkipReason.NoOdds);
        }

        if (contents.Count == 0)
        {
            return Skip(ContainerValuationSkipReason.NoContents);
        }

        var attributes = GameAttributeSerializer.Deserialize<CounterStrike2ContainerAttributes>(container.AttributesJson)
            ?? new CounterStrike2ContainerAttributes(0m, container.KeyItemIdentifier is not null);

        var tiers = new List<ContainerTier>(odds.Count);
        foreach (var tierOdds in odds.OrderBy(candidate => candidate.RarityIdentifier))
        {
            var items = new List<ContainerItem>();
            foreach (var content in contents.Where(candidate => candidate.RarityIdentifier == tierOdds.RarityIdentifier)
                .OrderBy(candidate => candidate.ItemIdentifier))
            {
                var item = BuildItem(content, attributes.StatTrakProbability, variantsByItem, pricesByVariant);
                if (item is null)
                {
                    return Skip(ContainerValuationSkipReason.InvalidFloatRange);
                }

                items.Add(item);
            }

            tiers.Add(new ContainerTier(tierOdds.Probability, items));
        }

        var keyPrice = attributes.RequiresKey ? KeyPrice(container, pricesByVariant) : 0m;
        var cost = Math.Round(ownReferencePrice + keyPrice, 4, MidpointRounding.AwayFromZero);

        var result = CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput(tiers, cost, options.MinimumPricedSharePercent / 100m));
        if (result.ExpectedValue is not { } expectedValue)
        {
            return Skip(ContainerValuationSkipReason.BelowMinimumPricedShare);
        }

        if (result.ReturnRatio is not { } returnRatio || returnRatio > LargestStoredReturnRatio)
        {
            return Skip(ContainerValuationSkipReason.ReturnRatioOutOfRange);
        }

        return new ContainerValuationOutcome(
            new ContainerValuationRow(
                container.ContainerIdentifier,
                today,
                expectedValue,
                cost,
                returnRatio,
                result.PricedContentShare,
                calculatedAtUtc),
            null);
    }

    /// <summary>A container needs its own reference price: no close is used for it (task ING-034 step 4).</summary>
    private static decimal? ReferencePriceOf(ContainerValuationContainer container, ILookup<int, ContainerValuationVariant> variantsByItem) =>
        variantsByItem[container.ItemIdentifier]
            .FirstOrDefault(variant => variant.VariantIdentifier == container.VariantIdentifier)?.ReferencePrice;

    /// <summary>The key's reference price when it has one, else <c>DefaultKeyPrice</c> (also without a key item).</summary>
    private decimal KeyPrice(ContainerValuationContainer container, Dictionary<int, decimal?> pricesByVariant)
    {
        if (container.KeyVariantIdentifier is { } keyVariant
            && pricesByVariant.TryGetValue(keyVariant, out var keyPrice)
            && keyPrice is { } price)
        {
            return price;
        }

        return options.DefaultKeyPrice;
    }

    /// <summary>Null when the item's float range is not a valid range.</summary>
    private static ContainerItem? BuildItem(
        ContainerValuationContent content,
        decimal statTrakProbability,
        ILookup<int, ContainerValuationVariant> variantsByItem,
        Dictionary<int, decimal?> pricesByVariant)
    {
        var variants = variantsByItem[content.ItemIdentifier]
            .Select(variant => (Variant: variant, Attributes: GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(variant.AttributesJson)))
            .Where(candidate => candidate.Attributes is { IsSouvenir: false })
            .ToList();

        // An item without exteriors (a vanilla knife) has no wear to draw: only StatTrak splits its probability. StatTrak
        // counts only for an item that has it; gloves have none, so all of their probability is normal.
        var itemStatTrakProbability = variants.Any(candidate => candidate.Attributes!.IsStatTrak) ? statTrakProbability : 0m;
        if (variants.Count > 0 && variants.All(candidate => candidate.Attributes!.Exterior is null))
        {
            return new ContainerItem(
                content.ItemIdentifier,
                content.DropProbability,
                [.. variants.Select(candidate => new ContainerOutcome(
                    candidate.Variant.VariantIdentifier,
                    candidate.Attributes!.IsStatTrak ? itemStatTrakProbability : 1m - itemStatTrakProbability,
                    pricesByVariant[candidate.Variant.VariantIdentifier]))]);
        }

        var itemAttributes = GameAttributeSerializer.Deserialize<CounterStrike2ItemAttributes>(content.ItemAttributesJson);
        var minimumFloat = itemAttributes?.MinimumFloat ?? 0m;
        var maximumFloat = itemAttributes?.MaximumFloat ?? 1m;
        if (minimumFloat < 0m || maximumFloat > 1m || minimumFloat >= maximumFloat)
        {
            return null;
        }

        var outcomes = new List<ContainerOutcome>();
        foreach (var probability in CounterStrike2OutcomeProbabilityBuilder.Build(minimumFloat, maximumFloat, itemStatTrakProbability, ExteriorDropBands.Default))
        {
            var match = variants.FirstOrDefault(candidate =>
                candidate.Attributes!.Exterior == probability.Exterior && candidate.Attributes.IsStatTrak == probability.IsStatTrak);
            decimal? price = match.Variant is null ? null : pricesByVariant[match.Variant.VariantIdentifier];
            outcomes.Add(new ContainerOutcome(match.Variant?.VariantIdentifier ?? 0, probability.Probability, price));
        }

        return new ContainerItem(content.ItemIdentifier, content.DropProbability, outcomes);
    }

    private static ContainerValuationOutcome Skip(ContainerValuationSkipReason reason) => new(null, reason);
}
