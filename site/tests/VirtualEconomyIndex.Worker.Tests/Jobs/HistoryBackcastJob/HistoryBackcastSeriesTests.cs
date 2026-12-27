using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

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
        options.SourceRules["PathOfExile2"] = new HistoryBackcastSourceRule { MinimumPriceDays = 5, MaximumOutlierFactor = 5 };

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

    /// <summary>Real sales of Exalted Fractal Horns of Inner Abysm: two copies with rare gems just before our first close halved its whole history to 23.</summary>
    [Fact]
    public void TwoDearSalesBeforeTheFirstOwnCloseDoNotLowerTheHistory()
    {
        decimal[] prices = [50.98m, 50.89m, 50.05m, 50.75m, 49.31m, 50.75m, 51.30m, 50.73m, 52.07m, 43.04m, 48.69m, 51.76m, 157.42m, 177.73m];
        var firstDay = new DateOnly(2026, 12, 9);
        var options = new HistoryBackcastJobOptions
        {
            OutlierNeighbourPrices = 5,
            MinimumPriceDays = 10,
            MedianSaleWindowDays = 5,
            MinimumNeighbourPrices = 3,
            MaximumAnchorDistanceDays = 7,
            MaximumScaleFactor = 5,
        };
        options.SourcePriority.Add("SteamListingHistory");
        options.SourceRules["SteamListingHistory"] = new HistoryBackcastSourceRule { MaximumOutlierFactor = 2 };

        var days = HistoryBackcastSeries.Create(
            1,
            prices.Select((price, index) => new BackcastSourcePoint(1, "SteamListingHistory", firstDay.AddDays(index), SourcePriceKind.MedianSale, price, "USD", 1)),
            new FirstOwnClose(firstDay.AddDays(prices.Length), 47.62m),
            firstDay.AddDays(prices.Length),
            new Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>(),
            options,
            out _);

        Assert.All(days, day => Assert.InRange(day.Price, 40m, 55m));
    }
}
