using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests;

/// <summary><see cref="ReferencePriceCalculator"/> with offers as they were seen on 23 December 2026.</summary>
public sealed class ReferencePriceCalculatorTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 21, 0, 0, DateTimeKind.Utc);

    /// <summary>One seller's knife on three marketplaces does not hide the ones that others sell for a tenth.</summary>
    [Fact]
    public void The_cheapest_offer_leads_where_everyone_can_buy_it()
    {
        Assert.Equal(129.61m, Price(true, 128m, 131.21m, 1300.93m, 1313.94m, 1315.07m));
        Assert.Equal(1313.94m, Price(false, 128m, 131.21m, 1300.93m, 1313.94m, 1315.07m));
    }

    [Theory]
    [InlineData(true, 118.46, 335.67, 118.46)]
    [InlineData(false, 118.46, 335.67, 227.07)]
    [InlineData(true, 10, 14, 12)]
    public void Of_two_offers_the_dearer_one_counts_up_to_the_factor(bool cheapestOfferLeads, double first, double second, double expected) =>
        Assert.Equal((decimal)expected, Price(cheapestOfferLeads, (decimal)first, (decimal)second));

    [Fact]
    public void Offers_that_agree_keep_their_median() => Assert.Equal(22m, Price(true, 20m, 21m, 22m, 23m, 24m));

    private static decimal? Price(bool cheapestOfferLeads, params decimal[] asks) => ReferencePriceCalculator.Calculate(
        [.. asks.Select((ask, index) => new MarketplaceAsk((short)(index + 1), ask, 2, Now, true))],
        new ReferencePriceRule(TimeSpan.FromHours(6), 2m, 3m, 1, CheapestOfferLeads: cheapestOfferLeads),
        Now,
        null).Price;
}
