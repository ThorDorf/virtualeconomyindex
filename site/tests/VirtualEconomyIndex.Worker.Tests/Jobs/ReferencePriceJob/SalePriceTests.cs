using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob;

/// <summary><see cref="SalePrice"/> with prices of the evening of 23 December 2026.</summary>
public sealed class SalePriceTests
{
    private static readonly SalePriceRuleOptions SalesAlways = new();
    private static readonly SalePriceRuleOptions SalesBelowFarOffers = new() { OffersCountUpToTimesSales = 1.5m };

    [Theory]
    [InlineData(49, 1_001)]
    [InlineData(17_695, 11_990)]
    public void Where_sales_always_lead_they_replace_a_lower_and_a_higher_offer(double offer, double sale)
    {
        var row = new SalePrice("ffxiv", (decimal)sale).ApplyTo(Offered((decimal)offer), SalesAlways);

        Assert.Equal((decimal)sale, row.Price);
        Assert.True(row.IsFromSales);
        Assert.Equal((decimal)offer, row.LowestPrice);
    }

    [Theory]
    [InlineData(87_900, 20_020, true)]
    [InlineData(150, 100, false)]
    [InlineData(80, 100, false)]
    public void Elsewhere_only_an_offer_far_above_the_sales_gives_way(double offer, double sale, bool isFromSales)
    {
        var row = new SalePrice("eve", (decimal)sale).ApplyTo(Offered((decimal)offer), SalesBelowFarOffers);

        Assert.Equal((decimal)(isFromSales ? sale : offer), row.Price);
        Assert.Equal(isFromSales, row.IsFromSales);
    }

    [Fact]
    public void What_nobody_offers_stays_without_a_price() =>
        Assert.Null(new SalePrice("ffxiv", 100m).ApplyTo(Offered(null), SalesAlways).Price);

    [Fact]
    public void One_absurd_sale_does_not_move_the_median() =>
        Assert.Equal(105m, SalePrice.Median([110m, 1m, 100m, 999_999_999m]));

    [Fact]
    public void Two_cheap_sales_are_not_the_price_of_an_item_that_is_seldom_sold()
    {
        // Blood Gamma M in EVE Online on 26 December 2026.
        var today = new DateOnly(2026, 12, 26);
        (DateOnly, decimal)[] sales =
        [
            (new(2026, 12, 24), 85_400m), (new(2026, 12, 23), 85_400m), (new(2026, 12, 22), 4_830_000m), (new(2026, 12, 16), 3_510_000m),
            (new(2026, 12, 11), 4_650_000m), (new(2026, 12, 10), 4_650_000m), (new(2026, 12, 8), 4_650_000m), (new(2026, 12, 5), 3_760_000m),
        ];

        Assert.Equal(4_650_000m, SalePrice.Median(SalePrice.OfDays(sales, new() { SaleDays = 8, MinimumSaleDays = 7, OldestSaleDays = 30 }, today)));
        Assert.Equal(3, SalePrice.OfDays(sales, new() { SaleDays = 8 }, today).Count);
    }

    private static ReferencePriceRow Offered(decimal? price) =>
        new(7, price, price, price, 1, 1, null, 1, price ?? 0m, new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc));
}
