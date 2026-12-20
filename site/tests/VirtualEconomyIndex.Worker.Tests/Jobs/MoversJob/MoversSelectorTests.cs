using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary>Eligibility and ranking of <see cref="MoversSelector"/> (ING-032 steps 2 and 3).</summary>
public sealed class MoversSelectorTests
{
    private static readonly MoversJobOptions Defaults = new();

    private static MoversCandidate Candidate(
        int variant,
        decimal change,
        decimal price = 10.00m,
        int marketplaceCount = 3,
        int? liquidityScore = 40) =>
        new(variant, price, marketplaceCount, liquidityScore, change, change, change);

    [Fact]
    public void The_defaults_are_the_values_of_the_task()
    {
        Assert.Equal([MoversWindowKeys.Hours24, MoversWindowKeys.Days7, MoversWindowKeys.Days30], Defaults.EffectiveWindows);
        Assert.Equal(50, Defaults.ListSize);
        Assert.Equal(1.00m, Defaults.MinimumPrice);
        Assert.Equal(3, Defaults.MinimumMarketplaces);
        Assert.Equal(40, Defaults.MinimumLiquidityScore);
    }

    [Fact]
    public void The_window_keys_are_exactly_24_hours_7_days_and_30_days()
    {
        Assert.Equal(["24-hours", "7-days", "30-days"], new MoversJobOptions().EffectiveWindows);
    }

    [Fact]
    public void A_price_below_the_minimum_excludes_the_variant()
    {
        var entries = MoversSelector.Select([Candidate(1, 5m, price: 0.99m), Candidate(2, 4m, price: 1.00m)], MoversWindowKeys.Hours24, MoversDirection.Gainers, Defaults);

        Assert.Equal([2], entries.Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void Fewer_marketplaces_than_the_minimum_exclude_the_variant()
    {
        var entries = MoversSelector.Select([Candidate(1, 5m, marketplaceCount: 2), Candidate(2, 4m, marketplaceCount: 3)], MoversWindowKeys.Hours24, MoversDirection.Gainers, Defaults);

        Assert.Equal([2], entries.Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void A_liquidity_score_below_the_minimum_or_missing_excludes_the_variant()
    {
        var entries = MoversSelector.Select(
            [Candidate(1, 5m, liquidityScore: 39), Candidate(2, 4m, liquidityScore: null), Candidate(3, 3m, liquidityScore: 40)],
            MoversWindowKeys.Hours24,
            MoversDirection.Gainers,
            Defaults);

        Assert.Equal([3], entries.Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void A_missing_change_in_the_window_excludes_the_variant()
    {
        var onlyDay = new MoversCandidate(1, 10m, 3, 50, 5m, null, null);
        var both = Candidate(2, 4m);

        Assert.Equal([1, 2], MoversSelector.Select([onlyDay, both], MoversWindowKeys.Hours24, MoversDirection.Gainers, Defaults).Select(entry => entry.VariantIdentifier).Order());
        Assert.Equal([2], MoversSelector.Select([onlyDay, both], MoversWindowKeys.Days7, MoversDirection.Gainers, Defaults).Select(entry => entry.VariantIdentifier));
        Assert.Equal([2], MoversSelector.Select([onlyDay, both], MoversWindowKeys.Days30, MoversDirection.Gainers, Defaults).Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void A_zero_change_is_in_neither_list()
    {
        var candidates = new[] { Candidate(1, 0m), Candidate(2, 1m), Candidate(3, -1m) };

        Assert.Equal([2], MoversSelector.Select(candidates, MoversWindowKeys.Hours24, MoversDirection.Gainers, Defaults).Select(entry => entry.VariantIdentifier));
        Assert.Equal([3], MoversSelector.Select(candidates, MoversWindowKeys.Hours24, MoversDirection.Losers, Defaults).Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void Gainers_are_the_highest_changes_and_losers_the_lowest_with_ties_by_variant_identifier()
    {
        var candidates = new[]
        {
            Candidate(5, 10m), Candidate(3, 10m), Candidate(4, 20m), Candidate(1, -10m), Candidate(2, -10m), Candidate(6, -30m), Candidate(7, 1m),
        };
        var small = new MoversJobOptions { ListSize = 3 };

        var gainers = MoversSelector.Select(candidates, MoversWindowKeys.Hours24, MoversDirection.Gainers, small);
        var losers = MoversSelector.Select(candidates, MoversWindowKeys.Hours24, MoversDirection.Losers, small);

        Assert.Equal([4, 3, 5], gainers.Select(entry => entry.VariantIdentifier));
        Assert.Equal([1, 2, 3], gainers.Select(entry => (int)entry.Position));
        Assert.Equal([6, 1, 2], losers.Select(entry => entry.VariantIdentifier));
        Assert.Equal([1, 2, 3], losers.Select(entry => (int)entry.Position));
    }

    [Fact]
    public void Fewer_eligible_rows_than_the_list_size_give_a_shorter_list()
    {
        var candidates = Enumerable.Range(1, 7).Select(variant => Candidate(variant, variant)).ToList();

        Assert.Equal(7, MoversSelector.Select(candidates, MoversWindowKeys.Days7, MoversDirection.Gainers, Defaults).Count);
        Assert.Empty(MoversSelector.Select(candidates, MoversWindowKeys.Days7, MoversDirection.Losers, Defaults));
    }

    [Fact]
    public void The_list_is_cut_at_the_list_size()
    {
        var candidates = Enumerable.Range(1, 60).Select(variant => Candidate(variant, variant)).ToList();

        var gainers = MoversSelector.Select(candidates, MoversWindowKeys.Days30, MoversDirection.Gainers, Defaults);

        Assert.Equal(50, gainers.Count);
        Assert.Equal(60, gainers[0].VariantIdentifier);
        Assert.Equal(11, gainers[^1].VariantIdentifier);
    }

    [Theory]
    [InlineData("10.00", "25.0000", "8.0000")]
    [InlineData("10.00", "-20.0000", "12.5000")]
    [InlineData("1.00", "3.0000", "0.9709")]
    [InlineData("2.00", "-33.3333", "3.0000")]
    public void The_previous_price_is_the_price_divided_by_one_plus_the_change_rounded_to_four_decimals(string price, string change, string expected)
    {
        var entry = Assert.Single(MoversSelector.Select(
            [new MoversCandidate(1, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture), 3, 40, decimal.Parse(change, System.Globalization.CultureInfo.InvariantCulture), null, null)],
            MoversWindowKeys.Hours24,
            decimal.Parse(change, System.Globalization.CultureInfo.InvariantCulture) > 0 ? MoversDirection.Gainers : MoversDirection.Losers,
            Defaults));

        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), entry.PreviousPrice);
    }

    [Fact]
    public void A_change_of_minus_one_hundred_percent_or_less_cannot_be_divided_and_is_left_out()
    {
        var entries = MoversSelector.Select([Candidate(1, -100m), Candidate(2, -150m), Candidate(3, -99m)], MoversWindowKeys.Hours24, MoversDirection.Losers, Defaults);

        Assert.Equal([3], entries.Select(entry => entry.VariantIdentifier));
    }
}
