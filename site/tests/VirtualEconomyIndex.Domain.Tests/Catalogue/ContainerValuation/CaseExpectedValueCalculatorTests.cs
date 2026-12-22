#pragma warning disable IDE0130
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class CaseExpectedValueCalculatorTests
{
    private const decimal MinimumPricedShare = 0.90m;

    private static ContainerTier SingleOutcomeTier(decimal probability, int identifier, decimal price) =>
        new(probability, [new ContainerItem(identifier, null, [new ContainerOutcome(identifier, 1m, price)])]);

    private static ContainerItem PricedItem(int identifier, decimal price, decimal? explicitProbability = null) =>
        new(identifier, explicitProbability, [new ContainerOutcome(identifier, 1m, price)]);

    private static IReadOnlyList<ContainerTier> SpecificationExampleTiers() =>
    [
        SingleOutcomeTier(0.7992m, 1, 0.40m),
        SingleOutcomeTier(0.1598m, 2, 2.10m),
        SingleOutcomeTier(0.032m, 3, 9.50m),
        SingleOutcomeTier(0.0064m, 4, 48.00m),
        SingleOutcomeTier(0.0026m, 5, 620.00m),
    ];

    [Fact]
    public void Specification_worked_example_of_section_5_4()
    {
        var result = CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput(SpecificationExampleTiers(), 3.39m, MinimumPricedShare, 0m));

        Assert.Equal(2.8785m, result.ExpectedValue);
        Assert.Equal(2.88m, Math.Round(result.ExpectedValue!.Value, 2, MidpointRounding.AwayFromZero));
        Assert.Equal(3.39m, result.Cost);
        Assert.Equal(-0.1509m, result.ReturnOnInvestment);
        Assert.Equal(0.8491m, result.ReturnRatio);
        Assert.Equal(0.0410m, result.ChanceOfProfit);
        Assert.Equal(1.0000m, result.PricedContentShare);
        Assert.Equal(5, result.Contributions.Count);
        Assert.Equal(new ContainerItemContribution(5, 0.0026m, 620.00m, 1.6120m), result.Contributions[4]);
    }

    [Fact]
    public void Unpriced_outcome_spreads_its_probability_over_the_other_outcomes_of_the_item()
    {
        var item = new ContainerItem(
            1,
            null,
            [new ContainerOutcome(11, 0.5m, 10.00m), new ContainerOutcome(12, 0.3m, 20.00m), new ContainerOutcome(13, 0.2m, null)]);

        var result = CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput([new ContainerTier(1m, [item])], 5m, 0m, 0m));

        var contribution = Assert.Single(result.Contributions);
        Assert.Equal(13.75m, contribution.Value);
        Assert.Equal(1m, contribution.Probability);
        Assert.Equal(13.75m, result.ExpectedValue);
    }

    [Fact]
    public void Chance_of_profit_uses_the_spread_probability_of_priced_outcomes()
    {
        var item = new ContainerItem(
            1,
            null,
            [new ContainerOutcome(11, 0.5m, 10.00m), new ContainerOutcome(12, 0.3m, 20.00m), new ContainerOutcome(13, 0.2m, null)]);

        var result = CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput([new ContainerTier(1m, [item])], 15m, 0m, 0m));

        Assert.Equal(0.375m, result.ChanceOfProfit);
    }

    [Fact]
    public void Items_of_a_tier_are_equally_likely()
    {
        var tier = new ContainerTier(0.5m, [PricedItem(1, 10m), PricedItem(2, 30m)]);

        var result = CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput([tier], 1m, MinimumPricedShare, 0m));

        Assert.Equal(10.00m, result.ExpectedValue);
        Assert.Equal(0.25m, result.Contributions[0].Probability);
        Assert.Equal(0.25m, result.Contributions[1].Probability);
    }

    [Fact]
    public void Explicit_probabilities_weight_the_items_when_every_item_of_the_tier_has_one()
    {
        var tier = new ContainerTier(0.5m, [PricedItem(1, 10m, 0.3m), PricedItem(2, 30m, 0.1m)]);

        var result = CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput([tier], 1m, MinimumPricedShare, 0m));

        Assert.Equal(7.50m, result.ExpectedValue);
        Assert.Equal(0.375m, result.Contributions[0].Probability);
        Assert.Equal(0.125m, result.Contributions[1].Probability);
    }

    [Fact]
    public void Explicit_probabilities_are_ignored_when_one_item_of_the_tier_has_none()
    {
        var tier = new ContainerTier(0.5m, [PricedItem(1, 10m, 0.3m), PricedItem(2, 30m)]);

        var result = CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput([tier], 1m, 0m, 0m));

        Assert.Equal(10.00m, result.ExpectedValue);
    }

    [Fact]
    public void An_item_without_value_passes_its_share_to_the_rest_of_the_tier()
    {
        var unpricedItem = new ContainerItem(3, null, [new ContainerOutcome(3, 1m, null)]);
        var tier = new ContainerTier(0.5m, [PricedItem(1, 10m), PricedItem(2, 30m), unpricedItem]);

        var result = CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput([tier], 1m, 0m, 0m));

        Assert.Equal(10.00m, result.ExpectedValue);
        Assert.Equal(new ContainerItemContribution(3, 0m, null, 0m), result.Contributions[2]);
    }

    [Fact]
    public void Below_the_minimum_priced_share_there_is_no_expected_value()
    {
        var outcomes = Enumerable.Range(1, 10)
            .Select(identifier => new ContainerOutcome(identifier, 0.1m, identifier <= 8 ? 5m : null))
            .ToList();
        var tier = new ContainerTier(1m, [new ContainerItem(1, null, outcomes)]);

        var result = CaseExpectedValueCalculator.Calculate(new CaseExpectedValueInput([tier], 3.39m, MinimumPricedShare, 0m));

        Assert.Equal(0.8000m, result.PricedContentShare);
        Assert.Null(result.ExpectedValue);
        Assert.Null(result.ReturnOnInvestment);
        Assert.Null(result.ReturnRatio);
        Assert.Null(result.ChanceOfProfit);
        Assert.Single(result.Contributions);
    }

    [Fact]
    public void The_priced_share_counts_outcomes_by_their_chance_and_not_by_their_number()
    {
        // 9 of 11 items have a price, 82 percent; the two without one are 0.2 percent of the openings.
        var common = new ContainerTier(0.99m, [PricedItem(1, 1m)]);
        var rareItems = Enumerable.Range(2, 10)
            .Select(identifier => new ContainerItem(identifier, null, [new ContainerOutcome(identifier, 1m, identifier <= 9 ? 100m : null)]))
            .ToList();
        var input = new CaseExpectedValueInput([common, new ContainerTier(0.01m, rareItems)], 1m, MinimumPricedShare, 0.5m);

        var result = CaseExpectedValueCalculator.Calculate(input);

        Assert.Equal(0.9980m, result.PricedContentShare);
        Assert.Equal([1m, 0.8m], result.PricedTierShares);
        Assert.Equal(1.99m, result.ExpectedValue);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(4, false)]
    [InlineData(0, false)]
    public void Every_tier_needs_its_own_share_of_prices(int pricedRareItems, bool hasValue)
    {
        var rareItems = Enumerable.Range(1, 10)
            .Select(identifier => new ContainerItem(identifier, null, [new ContainerOutcome(identifier, 1m, identifier <= pricedRareItems ? 100m : null)]))
            .ToList();
        var input = new CaseExpectedValueInput(
            [new ContainerTier(0.9974m, [PricedItem(20, 1m)]), new ContainerTier(0.0026m, rareItems)], 1m, MinimumPricedShare, 0.5m);

        Assert.Equal(hasValue, CaseExpectedValueCalculator.Calculate(input).ExpectedValue is not null);
    }

    [Fact]
    public void A_tier_without_items_counts_as_unpriced()
    {
        var input = new CaseExpectedValueInput(
            [new ContainerTier(0.9974m, [PricedItem(20, 1m)]), new ContainerTier(0.0026m, [])], 1m, MinimumPricedShare, 0.5m);

        Assert.Null(CaseExpectedValueCalculator.Calculate(input).ExpectedValue);
    }

    [Fact]
    public void Cost_zero_gives_no_returns()
    {
        var result = CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput(SpecificationExampleTiers(), 0m, MinimumPricedShare, 0m));

        Assert.Equal(2.8785m, result.ExpectedValue);
        Assert.Null(result.ReturnOnInvestment);
        Assert.Null(result.ReturnRatio);
    }

    [Fact]
    public void Argument_outside_its_range_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput(SpecificationExampleTiers(), -1m, MinimumPricedShare, 0m)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput(SpecificationExampleTiers(), 1m, 1.5m, 0m)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput([SingleOutcomeTier(1.2m, 1, 1m)], 1m, MinimumPricedShare, 0m)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CaseExpectedValueCalculator.Calculate(
            new CaseExpectedValueInput([SingleOutcomeTier(0.5m, 1, -1m)], 1m, MinimumPricedShare, 0m)));
        Assert.Throws<ArgumentNullException>(() => CaseExpectedValueCalculator.Calculate(null!));
    }
}
