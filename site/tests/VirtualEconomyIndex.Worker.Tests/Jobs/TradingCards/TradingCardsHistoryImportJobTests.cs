using VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.TradingCards;

public sealed class TradingCardsHistoryImportJobTests
{
    private static readonly HistoryImportProgress Progress = new(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), 0);

    private static readonly Dictionary<string, (int Variant, int Place)> Variants = new() { ["first"] = (11, 0), ["second"] = (12, 1), ["third"] = (13, 2) };

    [Fact]
    public void TheFirstCardsGetEveryDayAndTheLaterOnesTheLastDaysOnly()
    {
        var selected = TradingCardsHistoryImportJob.SelectVariants(Variants, new TradingCardGameOptions { CardsWithFullHistory = 2, LaterCardsMaximumDays = 90 }, Progress);

        Assert.Equal((11, DateOnly.MinValue), selected["first"]);
        Assert.Equal((12, DateOnly.MinValue), selected["second"]);
        Assert.Equal((13, new DateOnly(2026, 10, 3)), selected["third"]);
    }

    [Fact]
    public void WithoutALimitEveryCardGetsEveryDay() => Assert.All(
        TradingCardsHistoryImportJob.SelectVariants(Variants, new TradingCardGameOptions { LaterCardsMaximumDays = 90 }, Progress).Values,
        target => Assert.Equal(DateOnly.MinValue, target.FirstDay));
}
