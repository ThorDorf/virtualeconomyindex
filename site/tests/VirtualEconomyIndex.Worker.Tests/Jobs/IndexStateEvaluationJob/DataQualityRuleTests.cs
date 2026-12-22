using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJob;

/// <summary>The pure decisions of the data-quality rules (task ING-040 step 4), with the default thresholds.</summary>
public sealed class DataQualityRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Theory]
    [InlineData(30, true)]
    [InlineData(29, false)]
    public void History_needs_the_minimum_number_of_closes_in_the_window(int closesInWindow, bool expected) =>
        Assert.Equal(expected, DataQualityCriteria.HistoryPasses(closesInWindow, 30, null, 0, Today));

    [Fact]
    public void The_history_window_is_the_minimum_plus_the_gap_days_ending_yesterday()
    {
        // 30 + 2 complete days: 2026-11-30 to 2026-12-31, so 30 closes in it allow exactly 2 gaps and 29 closes mean 3 gaps.
        Assert.Equal(new DateOnly(2026, 11, 30), DataQualityCriteria.HistoryWindowStart(Today, 30, 2));
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(9, false)]
    public void A_released_page_needs_a_close_on_every_complete_day_since_release(int closesSinceRelease, bool expected) =>
        Assert.Equal(expected, DataQualityCriteria.HistoryPasses(0, 30, Today.AddDays(-10), closesSinceRelease, Today));

    [Fact]
    public void A_reason_is_cut_to_200_characters() =>
        Assert.Equal(200, DataQualityCriteria.CutReason(new string('x', 250)).Length);

    [Fact]
    public void An_item_with_three_marketplaces_thirty_days_an_image_a_category_and_a_rarity_passes()
    {
        var result = ItemDataQualityRule.Evaluate(new ItemFacts(7, true, true, true, true, 3, 30, null, 0), new MarketplaceHistoryRule(), Today);

        Assert.Equal(new PageDataQualityResult(7, true, null), result);
    }

    [Fact]
    public void An_item_on_one_marketplace_without_image_fails_with_every_reason()
    {
        var result = ItemDataQualityRule.Evaluate(new ItemFacts(7, false, true, false, true, 1, 12, null, 0), new MarketplaceHistoryRule(), Today);

        Assert.False(result.Passes);
        Assert.Equal("1 of 3 marketplaces with a current price; 12 of 30 days of history; no image; no rarity", result.Reason);
    }

    [Fact]
    public void A_variant_needs_the_liquidity_score()
    {
        var rule = new VariantRule();

        Assert.True(VariantDataQualityRule.Evaluate(new VariantFacts(3, 4, 30, null, 0, 25), rule, Today).Passes);
        Assert.Equal("liquidity score 24 below 25", VariantDataQualityRule.Evaluate(new VariantFacts(3, 4, 30, null, 0, 24), rule, Today).Reason);
        Assert.Equal("liquidity score unknown below 25", VariantDataQualityRule.Evaluate(new VariantFacts(3, 4, 30, null, 0, null), rule, Today).Reason);
    }

    [Fact]
    public void A_case_needs_contents_and_ninety_percent_priced_today()
    {
        var rule = new ContainerRule();

        Assert.True(ContainerDataQualityRule.Evaluate(new ContainerFacts(2, 3, 30, null, 0, true, 0.9m), rule, Today).Passes);
        Assert.Equal("89 of 90 percent of contents priced", ContainerDataQualityRule.Evaluate(new ContainerFacts(2, 3, 30, null, 0, true, 0.89m), rule, Today).Reason);
        Assert.Equal("no contents list; no valuation today", ContainerDataQualityRule.Evaluate(new ContainerFacts(2, 3, 30, null, 0, false, null), rule, Today).Reason);
    }

    [Theory]
    [InlineData(10, 7, true)]
    [InlineData(10, 6, false)]
    [InlineData(0, 0, false)]
    public void A_collection_needs_seventy_percent_of_its_items_passing(int itemCount, int passingCount, bool expected) =>
        Assert.Equal(expected, CollectionDataQualityRule.Evaluate(1, itemCount, passingCount, 70).Passes);

    [Theory]
    [InlineData(false, 10, true)]
    [InlineData(false, 9, false)]
    [InlineData(true, 5, true)]
    [InlineData(true, 4, false)]
    public void A_category_needs_ten_passing_items_and_a_weapon_list_five(bool isWeapon, int passingCount, bool expected) =>
        Assert.Equal(expected, ItemListDataQualityRule.Evaluate(1, isWeapon, passingCount, new ItemListRule()).Passes);

    [Fact]
    public void An_index_needs_thirty_daily_closes_and_a_methodology_page()
    {
        Assert.True(IndexDataQualityRule.Evaluate(1, 30, true, 30).Passes);
        Assert.Equal("29 of 30 daily closes; no published methodology page", IndexDataQualityRule.Evaluate(1, 29, false, 30).Reason);
    }

    [Fact]
    public void Movers_pages_need_twenty_rows_on_each_side()
    {
        Assert.True(MoversDataQualityRule.Evaluate(1, 20, 20, 20).Passes);
        Assert.Equal("19 of 20 loser rows", MoversDataQualityRule.Evaluate(1, 50, 19, 20).Reason);
    }

    [Fact]
    public void A_marketplace_needs_prices_fees_checked_within_ninety_days_and_a_review()
    {
        var rule = new MarketplaceRule();

        Assert.True(MarketplaceDataQualityRule.Evaluate(new MarketplaceFacts(1, true, 500, Today.AddDays(-90), true), rule, Today).Passes);
        Assert.Equal(
            $"499 of 500 items with a current price; fees last checked on {Today.AddDays(-91):yyyy-MM-dd}; no published review",
            MarketplaceDataQualityRule.Evaluate(new MarketplaceFacts(1, true, 499, Today.AddDays(-91), false), rule, Today).Reason);
        Assert.Equal(
            "not displayed; fees not confirmed",
            MarketplaceDataQualityRule.Evaluate(new MarketplaceFacts(1, false, 500, null, true), rule, Today).Reason);
    }

    [Theory]
    [InlineData(true, true, 100, null)]
    [InlineData(true, true, 99, "99 of 100 items priced on both")]
    [InlineData(true, false, 100, "a marketplace is not displayed")]
    [InlineData(false, true, 100, "not a chosen pair")]
    public void A_comparison_needs_a_chosen_pair_and_a_hundred_shared_items(bool isChosen, bool isDisplayed, int sharedItems, string? reason)
    {
        var result = MarketplaceComparisonDataQualityRule.Evaluate(1, isChosen, isDisplayed, sharedItems, new MarketplaceComparisonRule().MinimumSharedItems);

        Assert.Equal(reason is null, result.Passes);
        Assert.Equal(reason, result.Reason);
    }
}
