using VirtualEconomyIndex.Domain.Calculators.WhatIfPurchase;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.WhatIfPurchase;

public sealed class WhatIfPurchaseCalculatorTests
{
    [Theory]
    [InlineData(10000, "0.50", "0.75", "200", 15000, 5000, "50")]
    [InlineData(10000, "40", "30", "2.5", 7500, -2500, "-25")]
    [InlineData(10000, "31.20", "31.20", "3.2051282051282051282051282051", 10000, 0, "0")]
    [InlineData(1, "2", "1", "0.005", 1, 0, "-50")]
    public void The_worth_follows_the_price(long amountCents, string bought, string later, string quantity, long worthCents, long changeCents, string changePercent)
    {
        var result = WhatIfPurchaseCalculator.Calculate(amountCents, Number(bought), Number(later));

        Assert.Equal(new WhatIfPurchaseResult(Number(quantity), worthCents, changeCents, Number(changePercent)), result);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(100_000_001, 1, 1)]
    [InlineData(100, 0, 1)]
    [InlineData(100, 1, 0)]
    public void A_wrong_argument_throws(long amountCents, int bought, int later) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => WhatIfPurchaseCalculator.Calculate(amountCents, bought, later));

    private static decimal Number(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
