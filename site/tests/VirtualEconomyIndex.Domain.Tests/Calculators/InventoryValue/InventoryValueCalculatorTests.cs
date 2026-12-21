using VirtualEconomyIndex.Domain.Calculators.InventoryValue;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.InventoryValue;

public sealed class InventoryValueCalculatorTests
{
    private static InventoryHolding Holding(
        string name,
        decimal quantity,
        long? price,
        string category = "Cases",
        long? price24Hours = null,
        long? price7Days = null)
    {
        return new InventoryHolding(name, name, category, quantity, price, price24Hours, price7Days);
    }

    [Fact]
    public void Worked_example_of_section_5_5()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("Case", 2, 90, "Cases"),
            Holding("Skin", 1, 3120, "Skins"),
            Holding("Sticker", 1, null, "Stickers"),
        ]);

        Assert.Equal(3300, valuation.TotalValueCents);
        Assert.Equal(4m, valuation.ItemCount);
        Assert.Equal(3m, valuation.PricedCount);
        Assert.Equal(1m, valuation.UnpricedCount);
        Assert.Equal(["Skin", "Case", "Sticker"], valuation.Holdings.Select(entry => entry.Holding.Name));
        Assert.Equal([3120L, 180L], valuation.Holdings.Take(2).Select(entry => entry.TotalCents!.Value));
        Assert.Null(valuation.Holdings[2].TotalCents);
        Assert.Equal(["Skin", "Case"], valuation.TopHoldings.Select(entry => entry.Holding.Name));
        Assert.Equal(["Skins", "Cases"], valuation.ValueByCategory.Select(category => category.CategoryName));
    }

    [Fact]
    public void Empty_list_gives_zeros_and_null_changes()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate([]);

        Assert.Equal(0, valuation.TotalValueCents);
        Assert.Equal(0m, valuation.ItemCount);
        Assert.Equal(0m, valuation.PricedCount);
        Assert.Equal(0m, valuation.UnpricedCount);
        Assert.Empty(valuation.Holdings);
        Assert.Empty(valuation.TopHoldings);
        Assert.Empty(valuation.ValueByCategory);
        Assert.Null(valuation.Change24HoursRatio);
        Assert.Null(valuation.Change7DaysRatio);
    }

    [Fact]
    public void Change_uses_only_holdings_that_have_both_prices()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("A", 2, 110, price24Hours: 100, price7Days: 50),
            Holding("B", 1, 1000, price24Hours: null, price7Days: null),
            Holding("C", 1, 300, price24Hours: 200, price7Days: null),
        ]);

        // 24 hours: (2 x 110 + 300) / (2 x 100 + 200) - 1
        Assert.Equal(520m / 400m - 1m, valuation.Change24HoursRatio);
        // 7 days: only A has both: 220 / 100 - 1
        Assert.Equal(1.2m, valuation.Change7DaysRatio);
        Assert.Equal(1.2m, valuation.Holdings.Single(entry => entry.Holding.Name == "A").SevenDayChangeRatio);
        Assert.Null(valuation.Holdings.Single(entry => entry.Holding.Name == "C").SevenDayChangeRatio);
    }

    [Fact]
    public void Change_is_null_when_no_holding_has_both_prices()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("A", 1, 100, price24Hours: null, price7Days: null),
            Holding("B", 1, null, price24Hours: 100, price7Days: 100),
        ]);

        Assert.Null(valuation.Change24HoursRatio);
        Assert.Null(valuation.Change7DaysRatio);
    }

    [Fact]
    public void Unpriced_holding_with_earlier_prices_is_excluded_from_change()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("A", 1, 200, price24Hours: 100),
            Holding("B", 5, null, price24Hours: 100),
        ]);

        Assert.Equal(1m, valuation.Change24HoursRatio);
    }

    [Fact]
    public void Top_list_is_capped_at_ten_priced_holdings()
    {
        List<InventoryHolding> holdings = Enumerable.Range(1, 12)
            .Select(index => Holding($"Item {index:00}", 1, index * 100L))
            .ToList();
        holdings.Add(Holding("Unpriced", 1, null));

        InventoryValuation valuation = InventoryValueCalculator.Calculate(holdings);

        Assert.Equal(10, valuation.TopHoldings.Count);
        Assert.Equal("Item 12", valuation.TopHoldings[0].Holding.Name);
        Assert.Equal("Item 03", valuation.TopHoldings[9].Holding.Name);
        Assert.Equal(13, valuation.Holdings.Count);
        Assert.Equal("Unpriced", valuation.Holdings[^1].Holding.Name);
    }

    [Fact]
    public void Category_shares_sum_to_100()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("A", 1, 100, "One"),
            Holding("B", 1, 100, "Two"),
            Holding("C", 1, 100, "Three"),
        ]);

        Assert.Equal(3, valuation.ValueByCategory.Count);
        Assert.Equal(100m, valuation.ValueByCategory.Sum(category => category.SharePercent), 20);
    }

    [Fact]
    public void Equal_totals_are_ordered_by_name()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate(
        [
            Holding("Zeta", 1, 100),
            Holding("Alpha", 1, 100),
        ]);

        Assert.Equal(["Alpha", "Zeta"], valuation.Holdings.Select(entry => entry.Holding.Name));
    }

    [Fact]
    public void Fractional_line_total_is_rounded_half_up()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate([Holding("A", 1.5m, 5)]);

        Assert.Equal(8, valuation.TotalValueCents);
    }

    [Fact]
    public void Only_unpriced_holdings_give_total_zero_and_no_categories()
    {
        InventoryValuation valuation = InventoryValueCalculator.Calculate([Holding("A", 3, null)]);

        Assert.Equal(0, valuation.TotalValueCents);
        Assert.Equal(3m, valuation.UnpricedCount);
        Assert.Empty(valuation.ValueByCategory);
        Assert.Empty(valuation.TopHoldings);
    }

    [Fact]
    public void Exactly_5000_holdings_are_accepted()
    {
        List<InventoryHolding> holdings = Enumerable.Range(1, 5000).Select(index => Holding($"Item {index}", 1, 1)).ToList();

        Assert.Equal(5000, InventoryValueCalculator.Calculate(holdings).TotalValueCents);
    }

    [Fact]
    public void More_than_5000_holdings_throw()
    {
        List<InventoryHolding> holdings = Enumerable.Range(1, 5001).Select(index => Holding($"Item {index}", 1, 1)).ToList();

        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryValueCalculator.Calculate(holdings));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_not_above_zero_throws(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryValueCalculator.Calculate([Holding("A", quantity, 100)]));
    }

    [Fact]
    public void Negative_price_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InventoryValueCalculator.Calculate([Holding("A", 1, -1)]));
    }
}
