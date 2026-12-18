using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class MarketCapitalisationCalculatorTests
{
    [Fact]
    public void ListedSupply_of_seven_days_is_the_median()
    {
        Assert.Equal(162m, MarketCapitalisationCalculator.ListedSupply([150, 160, 165, 170, 158, 162, 166]));
    }

    [Fact]
    public void ListedSupply_of_an_even_count_is_the_mean_of_the_two_middle_values()
    {
        Assert.Equal(161m, MarketCapitalisationCalculator.ListedSupply([150, 160, 162, 170]));
    }

    [Fact]
    public void ListedSupply_of_an_empty_list_is_zero()
    {
        Assert.Equal(0m, MarketCapitalisationCalculator.ListedSupply([]));
    }

    [Fact]
    public void ListedSupply_does_not_change_the_input_order()
    {
        int[] totals = [3, 1, 2];

        MarketCapitalisationCalculator.ListedSupply(totals);

        Assert.Equal([3, 1, 2], totals);
    }

    [Fact]
    public void ListedSupply_negative_total_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MarketCapitalisationCalculator.ListedSupply([1, -1]));
    }

    [Fact]
    public void VariantCapitalisation_price_31_65_times_supply_162_is_5127_30()
    {
        Assert.Equal(5127.30m, MarketCapitalisationCalculator.VariantCapitalisation(31.65m, 162m));
    }

    [Fact]
    public void VariantCapitalisation_without_a_price_is_null()
    {
        Assert.Null(MarketCapitalisationCalculator.VariantCapitalisation(null, 162m));
    }

    [Fact]
    public void VariantCapitalisation_negative_price_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MarketCapitalisationCalculator.VariantCapitalisation(-1m, 1m));
    }

    [Fact]
    public void Total_of_four_variants_with_minimum_two_marketplaces()
    {
        VariantCapitalisationInput[] variants =
        [
            new(1, 31.65m, 4, [162, 162, 162], 162),
            new(2, 2.00m, 2, [1000, 1000, 1000], 1000),
            new(3, 500.00m, 1, [3, 3, 3], 3),
            new(4, null, 0, [10, 10, 10], null),
        ];

        CapitalisationTotal total = MarketCapitalisationCalculator.Total(variants, 2);

        Assert.Equal(7127.30m, total.ListedValue);
        Assert.Equal(4, total.VariantCount);
        Assert.Equal(2, total.PricedVariantCount);
        Assert.Equal(7127.30m, total.EstimatedCapitalisation);
    }

    [Fact]
    public void Total_estimated_capitalisation_is_null_when_a_counted_variant_has_no_estimated_supply()
    {
        VariantCapitalisationInput[] variants =
        [
            new(1, 31.65m, 4, [162], 162),
            new(2, 2.00m, 2, [1000], null),
            new(3, 500.00m, 1, [3], null),
            new(4, null, 0, [], null),
        ];

        CapitalisationTotal total = MarketCapitalisationCalculator.Total(variants, 2);

        Assert.Equal(7127.30m, total.ListedValue);
        Assert.Equal(4, total.VariantCount);
        Assert.Equal(2, total.PricedVariantCount);
        Assert.Null(total.EstimatedCapitalisation);
    }

    [Fact]
    public void Total_ignores_a_missing_estimated_supply_on_a_variant_that_is_not_counted()
    {
        VariantCapitalisationInput[] variants =
        [
            new(1, 10m, 3, [5], 8),
            new(2, 500m, 1, [3], null),
        ];

        CapitalisationTotal total = MarketCapitalisationCalculator.Total(variants, 2);

        Assert.Equal(50m, total.ListedValue);
        Assert.Equal(80m, total.EstimatedCapitalisation);
    }

    [Fact]
    public void Total_of_no_variants_is_zero()
    {
        CapitalisationTotal total = MarketCapitalisationCalculator.Total([], 2);

        Assert.Equal(new CapitalisationTotal(0m, 0m, 0, 0), total);
    }
}
