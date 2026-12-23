using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.RuneScape;

/// <summary>When the guide price of the Grand Exchange may stand for the days before the first published trade.</summary>
public sealed class GuidePriceHistoryTests
{
    private const int GuideDays = 100;

    private static readonly DateOnly FirstDay = new(2026, 1, 1);
    private static readonly DateOnly FirstTrade = FirstDay.AddDays(60);

    private static readonly RuneScapeHistoryImportJobOptions Options = new()
    {
        MaximumGuideDeviationPercent = 10m,
        MinimumGuideChangedDaysPercent = 10,
        MinimumGuideOverlapDays = 14,
    };

    [Fact]
    public void A_guide_price_that_follows_the_trades_fills_the_days_before_them()
    {
        var history = Join(Trades(40, price => price * 1.03m), Guide(day => 1000m + day));

        Assert.Equal(60, history.Count);
        Assert.Equal(FirstDay, history[0].Date);
        Assert.Equal(FirstTrade.AddDays(-1), history[^1].Date);
    }

    [Fact]
    public void One_that_is_far_from_the_trades_is_left_out() => Assert.Empty(Join(Trades(40, price => price * 1.2m), Guide(day => 1000m + day)));

    [Fact]
    public void One_that_stands_still_is_left_out() => Assert.Empty(Join(Trades(40, price => price), Guide(_ => 1000m)));

    [Fact]
    public void One_with_few_days_to_compare_is_left_out() => Assert.Empty(Join(Trades(5, price => price), Guide(day => 1000m + day)));

    [Fact]
    public void Nothing_comes_without_trades() => Assert.Empty(Join([], Guide(day => 1000m + day)));

    private static IReadOnlyList<SourceDailyPoint> Join(IReadOnlyList<SourceDailyPoint> trades, IReadOnlyList<SourceDailyPoint> guide) =>
        GuidePriceHistory.BeforeTrades(trades, guide, FirstDay, Options);

    /// <summary>From ten days before the first day that is kept.</summary>
    private static List<SourceDailyPoint> Guide(Func<int, decimal> priceOf) =>
        [.. Enumerable.Range(-10, GuideDays + 10).Select(day => new SourceDailyPoint(FirstDay.AddDays(day), "GuidePrice", priceOf(day), "RSCOINS", 1))];

    private static List<SourceDailyPoint> Trades(int count, Func<decimal, decimal> priceOf) =>
        [.. Enumerable.Range(60, count).Select(day => new SourceDailyPoint(FirstDay.AddDays(day), "AverageSale", priceOf(1000m + day), "RSCOINS", 1))];
}
