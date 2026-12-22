#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// Expected value, return and chance of profit of opening a container (product specification section 4.1).
/// Game-neutral: the caller supplies the tiers, the items of each tier and the priced outcomes of each item.
/// </summary>
public static class CaseExpectedValueCalculator
{
    private const int DecimalPlaces = 4;

    public static CaseExpectedValueResult Calculate(CaseExpectedValueInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Validate(input);

        var contributions = new List<ContainerItemContribution>();
        var expectedValue = 0m;
        var chanceOfProfit = 0m;
        var pricedTierShares = new List<decimal>(input.Tiers.Count);

        foreach (var tier in input.Tiers)
        {
            var itemValues = tier.Items.Select(ItemValue).ToList();
            var useExplicitProbabilities = tier.Items.Count > 0
                && tier.Items.All(item => item.ExplicitProbability is not null);
            pricedTierShares.Add(PricedTierShare(tier, useExplicitProbabilities));
            var valuedWeightTotal = 0m;
            for (var index = 0; index < tier.Items.Count; index++)
            {
                if (itemValues[index] is not null)
                {
                    valuedWeightTotal += Weight(tier.Items[index], useExplicitProbabilities);
                }
            }

            for (var index = 0; index < tier.Items.Count; index++)
            {
                var item = tier.Items[index];
                var value = itemValues[index];

                var itemProbability = value is not null && valuedWeightTotal > 0m
                    ? tier.Probability * Weight(item, useExplicitProbabilities) / valuedWeightTotal
                    : 0m;
                var contribution = value is { } itemValue ? itemProbability * itemValue : 0m;
                expectedValue += contribution;

                if (value is not null)
                {
                    var pricedProbabilityTotal = PricedProbabilityTotal(item);
                    foreach (var outcome in item.Outcomes)
                    {
                        if (outcome.Price is { } price && price > input.Cost)
                        {
                            chanceOfProfit += itemProbability * outcome.Probability / pricedProbabilityTotal;
                        }
                    }
                }

                contributions.Add(new ContainerItemContribution(
                    item.ItemIdentifier,
                    Round(itemProbability),
                    value is { } unroundedValue ? Round(unroundedValue) : null,
                    Round(contribution)));
            }
        }

        var tierProbabilityTotal = input.Tiers.Sum(tier => tier.Probability);
        var pricedContentShare = tierProbabilityTotal == 0m
            ? 0m
            : input.Tiers.Select((tier, index) => tier.Probability * pricedTierShares[index]).Sum() / tierProbabilityTotal;
        var roundedTierShares = pricedTierShares.Select(Round).ToList();
        if (pricedContentShare < input.MinimumPricedShare || pricedTierShares.Any(share => share < input.MinimumPricedTierShare))
        {
            return new CaseExpectedValueResult(
                ExpectedValue: null,
                input.Cost,
                ReturnOnInvestment: null,
                ReturnRatio: null,
                ChanceOfProfit: null,
                Round(pricedContentShare),
                roundedTierShares,
                contributions);
        }

        decimal? returnOnInvestment = null;
        decimal? returnRatio = null;
        if (input.Cost != 0m)
        {
            returnOnInvestment = Round((expectedValue - input.Cost) / input.Cost);
            returnRatio = Round(expectedValue / input.Cost);
        }

        return new CaseExpectedValueResult(
            Round(expectedValue),
            input.Cost,
            returnOnInvestment,
            returnRatio,
            Round(chanceOfProfit),
            Round(pricedContentShare),
            roundedTierShares,
            contributions);
    }

    /// <summary>
    /// Value of one item: the probability-weighted mean price of its priced outcomes, so that the probability of an
    /// unpriced outcome is spread over the other outcomes of the item. <see langword="null"/> when no outcome with a
    /// probability above 0 is priced.
    /// </summary>
    private static decimal? ItemValue(ContainerItem item)
    {
        var pricedProbabilityTotal = PricedProbabilityTotal(item);
        if (pricedProbabilityTotal == 0m)
        {
            return null;
        }

        var weightedPriceTotal = 0m;
        foreach (var outcome in item.Outcomes)
        {
            if (outcome.Price is { } price)
            {
                weightedPriceTotal += outcome.Probability * price;
            }
        }

        return weightedPriceTotal / pricedProbabilityTotal;
    }

    private static decimal PricedProbabilityTotal(ContainerItem item) =>
        item.Outcomes.Where(outcome => outcome.Price is not null).Sum(outcome => outcome.Probability);

    /// <summary>The share of the openings of this tier whose outcome has a price; 0 for a tier without items.</summary>
    private static decimal PricedTierShare(ContainerTier tier, bool useExplicitProbabilities)
    {
        var weightTotal = 0m;
        var pricedTotal = 0m;
        foreach (var item in tier.Items)
        {
            var weight = Weight(item, useExplicitProbabilities);
            var outcomeProbabilityTotal = item.Outcomes.Sum(outcome => outcome.Probability);
            weightTotal += weight;
            pricedTotal += outcomeProbabilityTotal == 0m ? 0m : weight * PricedProbabilityTotal(item) / outcomeProbabilityTotal;
        }

        return weightTotal == 0m ? 0m : pricedTotal / weightTotal;
    }

    private static decimal Weight(ContainerItem item, bool useExplicitProbabilities) =>
        useExplicitProbabilities ? item.ExplicitProbability!.Value : 1m;

    private static decimal Round(decimal value) =>
        Math.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);

    private static void Validate(CaseExpectedValueInput input)
    {
        ArgumentNullException.ThrowIfNull(input.Tiers, nameof(input));
        RequireProbability(input.MinimumPricedShare, nameof(input), "The minimum priced share must be between 0 and 1.");
        RequireProbability(input.MinimumPricedTierShare, nameof(input), "The minimum priced share of a tier must be between 0 and 1.");
        if (input.Cost < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(input), input.Cost, "The cost must not be negative.");
        }

        foreach (var tier in input.Tiers)
        {
            ArgumentNullException.ThrowIfNull(tier, nameof(input));
            ArgumentNullException.ThrowIfNull(tier.Items, nameof(input));
            RequireProbability(tier.Probability, nameof(input), "A tier probability must be between 0 and 1.");
            foreach (var item in tier.Items)
            {
                ArgumentNullException.ThrowIfNull(item, nameof(input));
                ArgumentNullException.ThrowIfNull(item.Outcomes, nameof(input));
                if (item.ExplicitProbability is { } explicitProbability)
                {
                    RequireProbability(explicitProbability, nameof(input), "An explicit item probability must be between 0 and 1.");
                }

                foreach (var outcome in item.Outcomes)
                {
                    ArgumentNullException.ThrowIfNull(outcome, nameof(input));
                    RequireProbability(outcome.Probability, nameof(input), "An outcome probability must be between 0 and 1.");
                    if (outcome.Price is < 0m)
                    {
                        throw new ArgumentOutOfRangeException(nameof(input), outcome.Price, "An outcome price must not be negative.");
                    }
                }
            }
        }
    }

    private static void RequireProbability(decimal probability, string parameterName, string message)
    {
        if (probability is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(parameterName, probability, message);
        }
    }
}
