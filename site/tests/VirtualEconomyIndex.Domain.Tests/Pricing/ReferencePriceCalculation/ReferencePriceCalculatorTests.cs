using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class ReferencePriceCalculatorTests
{
    private static readonly ReferencePriceRule Rule = new(TimeSpan.FromMinutes(360), 2.0m, 3.0m, 1);
    private static readonly DateTime NowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ConfirmedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    [Fact]
    public void Four_marketplaces_give_the_median_and_the_listing_figures()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 31.20m, 12), Ask(2, 30.85m, 5), Ask(3, 32.10m, 8), Ask(4, 35.40m, 140)]);

        Assert.Equal(31.65m, result.Price);
        Assert.Equal(4, result.MarketplaceCount);
        Assert.Equal(30.85m, result.LowestPrice);
        Assert.Equal((short)2, result.LowestMarketplaceIdentifier);
        Assert.Equal(35.40m, result.HighestPrice);
        Assert.Equal(165, result.TotalQuantity);
        Assert.Equal(5741.45m, result.ListedValue);
        Assert.False(result.IsLowConfidence);
        Assert.Empty(result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Three_marketplaces_give_the_middle_value()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.85m), Ask(2, 31.20m), Ask(3, 32.10m)]);

        Assert.Equal(31.20m, result.Price);
        Assert.Equal(3, result.MarketplaceCount);
        Assert.False(result.IsLowConfidence);
    }

    [Fact]
    public void Two_marketplaces_give_the_rounded_mean_with_low_confidence()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.01m)]);

        Assert.Equal(30.51m, result.Price);
        Assert.Equal(2, result.MarketplaceCount);
        Assert.True(result.IsLowConfidence);
    }

    [Fact]
    public void A_price_below_a_cent_keeps_the_decimals_of_the_rule()
    {
        ReferencePriceResult result = ReferencePriceCalculator.Calculate([Ask(1, 0.0042m)], Rule with { PriceDecimals = 4 }, NowUtc, null);

        Assert.Equal(0.0042m, result.Price);
    }

    [Fact]
    public void One_marketplace_has_low_confidence()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m)]);

        Assert.Equal(30.00m, result.Price);
        Assert.True(result.IsLowConfidence);
    }

    [Fact]
    public void An_ask_below_half_the_median_is_excluded()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 10.00m), Ask(2, 30.85m), Ask(3, 31.20m), Ask(4, 32.10m)]);

        Assert.Equal(31.20m, result.Price);
        Assert.Equal(3, result.MarketplaceCount);
        Assert.Equal(30.85m, result.LowestPrice);
        Assert.Equal([(short)1], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void An_ask_above_twice_the_median_is_excluded()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.00m), Ask(3, 70.00m)]);

        Assert.Equal(30.50m, result.Price);
        Assert.Equal(2, result.MarketplaceCount);
        Assert.Equal(31.00m, result.HighestPrice);
        Assert.Equal([(short)3], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void An_ask_exactly_at_a_bound_is_kept()
    {
        ReferencePriceResult result = Calculate([Ask(1, 15.00m), Ask(2, 30.00m), Ask(3, 60.00m)]);

        Assert.Equal(3, result.MarketplaceCount);
        Assert.Empty(result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Two_asks_that_agree_outweigh_the_previous_close()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.00m)], previousDailyClose: 10.00m);

        Assert.Equal(30.50m, result.Price);
        Assert.Empty(result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void One_ask_far_above_the_previous_close_gives_no_price()
    {
        ReferencePriceResult result = Calculate([Ask(1, 290_153.00m)], previousDailyClose: 8.14m);

        AssertNoPrice(result);
        Assert.Equal([(short)1], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Of_four_asks_in_two_groups_far_apart_the_lower_group_counts()
    {
        ReferencePriceResult result = Calculate([Ask(1, 8.14m), Ask(2, 8.20m), Ask(3, 290_153.00m), Ask(4, 290_153.00m)]);

        Assert.Equal(8.17m, result.Price);
        Assert.Equal([(short)3, (short)4], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Two_asks_without_a_previous_close_give_a_price()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.00m)]);

        Assert.Equal(30.50m, result.Price);
        Assert.True(result.IsLowConfidence);
    }

    [Fact]
    public void One_of_two_asks_far_from_the_previous_close_is_excluded()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 70.00m)], previousDailyClose: 31.00m);

        Assert.Equal(30.00m, result.Price);
        Assert.Equal(1, result.MarketplaceCount);
        Assert.Equal([(short)2], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Of_two_asks_far_apart_the_lower_one_counts()
    {
        // Seen live on 2026-12-22: the middle of these two was shown as a price of $145,080.57.
        ReferencePriceResult result = Calculate([Ask(1, 8.14m), Ask(2, 290_153.00m)]);

        Assert.Equal(8.14m, result.Price);
        Assert.Equal(8.14m, result.HighestPrice);
        Assert.Equal(1, result.MarketplaceCount);
        Assert.Equal([(short)2], result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Two_asks_exactly_at_the_two_ask_factor_both_count() =>
        Assert.Equal(20.00m, Calculate([Ask(1, 10.00m), Ask(2, 30.00m)]).Price);

    [Fact]
    public void A_price_under_half_a_cent_is_one_cent() =>
        Assert.Equal(0.01m, Calculate([Ask(1, 0.003m), Ask(2, 0.004m), Ask(3, 0.004m)]).Price);

    [Fact]
    public void A_wrong_previous_close_does_not_block_the_correct_lower_ask()
    {
        ReferencePriceResult result = Calculate([Ask(1, 8.14m), Ask(2, 290_153.00m)], previousDailyClose: 145_080.57m);

        Assert.Equal(8.14m, result.Price);
        Assert.Equal(8.14m, Calculate([Ask(1, 8.14m)], previousDailyClose: 145_080.57m).Price);
    }

    [Fact]
    public void The_previous_close_is_not_used_with_three_asks()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 30.85m), Ask(2, 31.20m), Ask(3, 32.10m)], previousDailyClose: 10.00m);

        Assert.Equal(31.20m, result.Price);
        Assert.Equal(3, result.MarketplaceCount);
    }

    [Fact]
    public void An_ask_seen_361_minutes_ago_is_ignored()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 30.00m), Ask(2, 31.00m, lastSeenAtUtc: NowUtc.AddMinutes(-361))]);

        Assert.Equal(30.00m, result.Price);
        Assert.Equal(1, result.MarketplaceCount);
        Assert.Empty(result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void An_ask_seen_exactly_360_minutes_ago_counts()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 30.00m), Ask(2, 31.00m, lastSeenAtUtc: NowUtc.AddMinutes(-360))]);

        Assert.Equal(30.50m, result.Price);
        Assert.Equal(2, result.MarketplaceCount);
    }

    [Fact]
    public void An_ask_with_quantity_0_is_ignored()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.00m, quantity: 0)]);

        Assert.Equal(30.00m, result.Price);
        Assert.Equal(1, result.MarketplaceCount);
    }

    [Fact]
    public void An_ask_not_included_in_the_reference_price_is_ignored()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 31.00m, includesInReferencePrice: false)]);

        Assert.Equal(30.00m, result.Price);
        Assert.Equal(1, result.MarketplaceCount);
    }

    [Fact]
    public void An_ask_with_price_0_is_ignored()
    {
        ReferencePriceResult result = Calculate([Ask(1, 30.00m), Ask(2, 0m)]);

        Assert.Equal(30.00m, result.Price);
        Assert.Equal(1, result.MarketplaceCount);
    }

    [Fact]
    public void An_empty_list_gives_no_price()
    {
        ReferencePriceResult result = Calculate([]);

        AssertNoPrice(result);
        Assert.Empty(result.ExcludedMarketplaceIdentifiers);
    }

    [Fact]
    public void Fewer_asks_than_the_minimum_give_no_price()
    {
        ReferencePriceRule rule = Rule with { MinimumMarketplaces = 3 };

        ReferencePriceResult result = ReferencePriceCalculator.Calculate(
            [Ask(1, 30.00m), Ask(2, 31.00m)], rule, NowUtc, null);

        AssertNoPrice(result);
    }

    [Fact]
    public void A_tie_for_the_lowest_price_goes_to_the_most_recent_ask()
    {
        ReferencePriceResult result = Calculate(
            [Ask(1, 30.00m, lastSeenAtUtc: NowUtc.AddMinutes(-10)), Ask(2, 30.00m, lastSeenAtUtc: NowUtc.AddMinutes(-5))]);

        Assert.Equal((short)2, result.LowestMarketplaceIdentifier);
    }

    [Fact]
    public void A_tie_in_price_and_time_goes_to_the_lowest_identifier()
    {
        ReferencePriceResult result = Calculate([Ask(7, 30.00m), Ask(3, 30.00m), Ask(5, 31.00m)]);

        Assert.Equal((short)3, result.LowestMarketplaceIdentifier);
    }

    [Fact]
    public void A_negative_maximum_age_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReferencePriceCalculator.Calculate(
            [], Rule with { MaximumAge = TimeSpan.FromMinutes(-1) }, NowUtc, null));

    [Fact]
    public void Huge_quantities_end_at_what_the_columns_hold()
    {
        var result = Calculate([Ask(1, 90_000_000m, int.MaxValue), Ask(2, 90_000_000m, int.MaxValue)]);

        Assert.Equal((90_000_000m, int.MaxValue, 9_999_999_999_999_999m), (result.Price, result.TotalQuantity, result.ListedValue));
    }

    [Fact]
    public void An_outlier_factor_below_1_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReferencePriceCalculator.Calculate(
            [], Rule with { OutlierFactor = 0.5m }, NowUtc, null));

    [Fact]
    public void A_two_ask_factor_below_1_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReferencePriceCalculator.Calculate(
            [], Rule with { TwoAskFactor = 0.5m }, NowUtc, null));

    [Fact]
    public void A_minimum_below_1_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReferencePriceCalculator.Calculate(
            [], Rule with { MinimumMarketplaces = 0 }, NowUtc, null));

    [Fact]
    public void A_previous_close_of_0_is_out_of_range() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ReferencePriceCalculator.Calculate(
            [], Rule, NowUtc, 0m));

    private static ReferencePriceResult Calculate(
        IReadOnlyList<MarketplaceAsk> asks, decimal? previousDailyClose = null) =>
        ReferencePriceCalculator.Calculate(asks, Rule, NowUtc, previousDailyClose);

    private static MarketplaceAsk Ask(
        short marketplaceIdentifier,
        decimal lowestPrice,
        int quantity = 1,
        DateTime? lastSeenAtUtc = null,
        bool includesInReferencePrice = true) =>
        new(marketplaceIdentifier, lowestPrice, quantity, lastSeenAtUtc ?? ConfirmedAtUtc, includesInReferencePrice);

    private static void AssertNoPrice(ReferencePriceResult result)
    {
        Assert.Null(result.Price);
        Assert.Null(result.LowestPrice);
        Assert.Null(result.HighestPrice);
        Assert.Null(result.LowestMarketplaceIdentifier);
        Assert.Equal(0, result.MarketplaceCount);
        Assert.Equal(0, result.TotalQuantity);
        Assert.Equal(0m, result.ListedValue);
        Assert.False(result.IsLowConfidence);
    }
}
