using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class PriceConfirmationRuleTests
{
    private static readonly PriceConfirmationRule Rule = new(20m, 40m, 5, 1m);

    [Theory]
    [InlineData("500 500 3500 3500 4500 4500", false, true)]
    [InlineData("1400 1435 1470 3520 4510 5500", false, true)]
    [InlineData("10 11 12 13 14 15 16", true, false)]
    [InlineData("10 13 13.01 13.02 13.03 13.04", false, false)]
    [InlineData("16 14 12 11 10 9", true, false)]
    [InlineData("16 9 9 9", false, false)]
    [InlineData("10 10 11.9", true, false)]
    [InlineData("0 5", false, false)]
    public void OnlyAMoveOfSeveralDaysWithoutAJumpIsConfirmed(string closes, bool isConfirmed, bool hasJump)
    {
        decimal[] prices = [.. closes.Split(' ').Select(close => decimal.Parse(close, System.Globalization.CultureInfo.InvariantCulture))];
        var change = prices[0] == 0m ? 100m : (prices[^1] / prices[0] - 1m) * 100m;

        Assert.Equal((isConfirmed, hasJump), (Rule.IsConfirmed(change, prices), Rule.HasJump(prices)));
    }
}
