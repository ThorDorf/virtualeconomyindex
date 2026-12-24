using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

namespace VirtualEconomyIndex.Domain.Tests.Fees;

public sealed class FlipRecordTests
{
    private static readonly PlayerExchangeTax GrandExchange = new(2m, StartPrice: 50m, Maximum: 5_000_000m, IsRoundedDown: true);

    /// <summary>Hours of the abyssal whip on 23 and 24 December 2026, from the prices of the RuneScape wiki.</summary>
    [Fact]
    public void AnHourCountsOnlyWhenTheProfitSurvivesTheTax()
    {
        var record = FlipRecord.Of([(691_492m, 705_996m), (690_693m, 703_618m), (null, 703_618m), (698_959m, 718_176m), (690_693m, null)], GrandExchange);

        Assert.Equal([385m, -1_147m, null, 4_854m, null], record.HourlyProfits);
        Assert.Equal(3, record.PricedHours);
        Assert.Equal(2, record.ProfitableHours);
        Assert.Equal(385m, record.TypicalProfit);
    }

    [Fact]
    public void TheMiddleOfTwoHoursIsNeverRoundedUp()
    {
        Assert.Equal(1m, new FlipRecord([1m, 2m]).TypicalProfit);
        Assert.Equal(-2m, new FlipRecord([-1m, -2m]).TypicalProfit);
        Assert.Null(new FlipRecord([null]).TypicalProfit);
    }
}
