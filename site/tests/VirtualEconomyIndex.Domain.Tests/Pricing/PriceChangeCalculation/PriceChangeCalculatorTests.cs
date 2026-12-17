using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing.PriceChangeCalculation;

public sealed class PriceChangeCalculatorTests
{
    [Fact]
    public void Calculate_gives_the_three_changes_of_the_sample_item()
    {
        PriceChangeSet set = PriceChangeCalculator.Calculate(31.65m, 31.40m, 30.10m, 33.00m);

        Assert.Equal(0.7962m, set.Change24Hours!.Value.Percent);
        Assert.Equal(5.1495m, set.Change7Days!.Value.Percent);
        Assert.Equal(-4.0909m, set.Change30Days!.Value.Percent);
    }

    [Fact]
    public void Calculate_gives_null_for_a_change_whose_earlier_value_is_missing_and_keeps_the_others()
    {
        PriceChangeSet set = PriceChangeCalculator.Calculate(31.65m, null, 30.10m, null);

        Assert.Null(set.Change24Hours);
        Assert.Equal(5.1495m, set.Change7Days!.Value.Percent);
        Assert.Null(set.Change30Days);
    }

    [Fact]
    public void Calculate_gives_null_for_a_zero_earlier_value()
    {
        PriceChangeSet set = PriceChangeCalculator.Calculate(31.65m, 0m, 0m, 0m);

        Assert.Null(set.Change24Hours);
        Assert.Null(set.Change7Days);
        Assert.Null(set.Change30Days);
    }

    [Fact]
    public void Calculate_gives_null_for_every_change_when_the_current_price_is_missing()
    {
        PriceChangeSet set = PriceChangeCalculator.Calculate(null, 31.40m, 30.10m, 33.00m);

        Assert.Null(set.Change24Hours);
        Assert.Null(set.Change7Days);
        Assert.Null(set.Change30Days);
    }
}
