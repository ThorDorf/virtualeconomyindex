using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using Xunit;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HistoryBackcastJob;

public sealed class HistoryBackcastSeriesTests
{
    /// <summary>Real prices of Amanamu's Tithe since the start of the league: the usual rule kept 65 for three days and then jumped to 570.</summary>
    [Fact]
    public void PricesThatRiseFastInANewLeagueStayInTheHistory()
    {
        decimal[] prices = [4.00m, 10.66m, 16.30m, 23.65m, 76.82m, 47.23m, 45.00m, 65.00m, 197.61m, 338.72m, 376.04m];
        var firstDay = new DateOnly(2026, 12, 12);
        var options = new HistoryBackcastJobOptions { MaximumOutlierFactor = 2, OutlierNeighbourPrices = 5, MaximumGapDays = 7, MinimumPriceDays = 10 };
        options.SourcePriority.Add("PathOfExile2");
        options.SourceRules["PathOfExile2"] = new HistoryBackcastSourceRule { MinimumPriceDays = 5, MaximumOutlierFactor = 4 };

        var days = HistoryBackcastSeries.Create(
            1,
            prices.Select((price, index) => new BackcastSourcePoint(1, "PathOfExile2", firstDay.AddDays(index), SourcePriceKind.AverageSale, price, SourcePriceDaily.GameCurrencyCode, null)),
            new FirstOwnClose(firstDay.AddDays(prices.Length), 569.73m),
            firstDay.AddDays(prices.Length),
            new Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> { [SourcePriceDaily.GameCurrencyCode] = [] },
            options,
            out _);

        Assert.Equal(prices[^7..], days.Select(day => day.Price).TakeLast(7));
    }
}
