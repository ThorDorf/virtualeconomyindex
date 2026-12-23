using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.TradeUpCalculator;

public sealed class TradeUpPriceCheckTests
{
    private static readonly DateTime Oldest = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(2, 10, 13, 1, true)]
    [InlineData(1, 10, 10, 1, false)]
    [InlineData(2, 10, 13.01, 1, false)]
    [InlineData(2, 10, 10, -1, false)]
    public void A_price_is_confirmed_when_several_marketplaces_agree_on_it_today(int marketplaces, decimal lowest, decimal highest, int hoursAfterOldest, bool expected)
    {
        var check = new TradeUpPriceCheck(2, 30m, Oldest);
        var price = new PriceReadModel(10m, "USD", null, null, Oldest.AddHours(hoursAfterOldest));

        Assert.Equal(expected, check.IsConfirmed(price, new TradeUpPriceEvidence(marketplaces, lowest, highest)));
        Assert.False(check.IsConfirmed(price, null));
        Assert.False(check.IsConfirmed(null, new TradeUpPriceEvidence(marketplaces, lowest, highest)));
    }
}
