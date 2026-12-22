using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HistoryBackcastJob;

public sealed class HistoryBackcastSeriesTests
{
    private static readonly DateOnly Friday = new(2026, 11, 6);
    private static readonly string[] Priority = ["SteamListingHistory", "CsFloatHistory", "RuneScapeWiki", "RuneScape3Wiki"];

    private static readonly Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> Rates = new()
    {
        [SourcePriceDaily.GameCurrencyCode] = [],
        ["EUR"] = [(Friday.AddDays(-1), 0.5m), (Friday, 0.8m), (Friday.AddDays(3), 0.9m)],
    };

    private static readonly HistoryBackcastJobOptions Options = CreateOptions();

    [Fact]
    public void A_series_is_scaled_to_the_first_own_close()
    {
        // Steam sits a quarter above the own close, and one odd sale on the day itself does not count.
        var days = Create(
            [Steam(Friday.AddDays(-1), 20m, "USD", 9), Steam(Friday, 12.5m, "USD"), Steam(Friday.AddDays(1), 12.5m, "USD"), Steam(Friday.AddDays(2), 30m, "USD")],
            new FirstOwnClose(Friday.AddDays(2), 10m),
            out _);

        Assert.Equal([16m, 10m, 10m], days.Select(day => day.Price));
        Assert.Equal(9, days[0].TotalQuantity);
    }

    [Fact]
    public void A_euro_point_is_converted_at_its_own_days_rate_and_a_weekend_at_the_most_recent_earlier_one()
    {
        var days = Create(
            [Steam(Friday.AddDays(-1), 10m, "EUR"), Steam(Friday, 10m, "EUR"), Steam(Friday.AddDays(1), 10m, "EUR")], new FirstOwnClose(Friday.AddDays(2), 12.5m), out var unconverted);

        Assert.Equal([20m, 12.5m, 12.5m], days.Select(day => day.Price));
        Assert.Equal(0, unconverted);
    }

    [Fact]
    public void The_history_of_the_games_own_exchange_is_not_scaled_and_needs_no_own_close()
    {
        BackcastSourcePoint[] points = [new(1, "RuneScape3Wiki", Friday, SourcePriceKind.AverageSale, 140m, SourcePriceDaily.GameCurrencyCode, 3)];

        Assert.Equal([140m, 140m], Create(points, new FirstOwnClose(Friday.AddDays(2), 147m), out _).Select(day => day.Price));
        Assert.Equal(Friday.AddDays(4), Create(points, null, out _)[^1].PriceDate);
        Assert.Empty(Create([Steam(Friday, 5m, "USD")], null, out _));
    }

    [Fact]
    public void One_source_gives_the_whole_series()
    {
        var days = Create(
            [CsFloat(Friday, 7m), Steam(Friday, 5m, "USD"), CsFloat(Friday.AddDays(1), 8m), Steam(Friday.AddDays(2), 6m, "USD")], new FirstOwnClose(Friday.AddDays(2), 5.5m), out _);

        Assert.Equal([5m, 5m], days.Select(day => day.Price));
    }

    [Fact]
    public void A_source_without_a_price_near_the_first_own_close_or_far_from_it_gives_way_to_the_next()
    {
        var close = new FirstOwnClose(Friday, 9.5m);

        Assert.Equal([9m], Create([Steam(Friday.AddDays(-8), 10m, "USD"), CsFloat(Friday.AddDays(-1), 9m), CsFloat(Friday, 10m)], close, out _).Select(day => day.Price));
        Assert.Equal([9m], Create([Steam(Friday.AddDays(-1), 51m, "USD"), CsFloat(Friday.AddDays(-1), 9m), CsFloat(Friday, 10m)], close, out _).Select(day => day.Price));
        Assert.Empty(Create([Steam(Friday.AddDays(-1), 51m, "USD")], close, out _));
    }

    [Fact]
    public void The_first_price_after_the_own_close_scales_when_there_is_none_before()
    {
        var days = Create([Steam(Friday.AddDays(-20), 4m, "USD"), Steam(Friday.AddDays(2), 5m, "USD")], new FirstOwnClose(Friday, 10m), out _);

        Assert.Equal(20, days.Count);
        Assert.All(days, day => Assert.Equal(8m, day.Price));
    }

    [Fact]
    public void A_day_without_a_point_repeats_the_day_before_up_to_the_first_own_close()
    {
        var days = Create([Steam(Friday, 5m, "USD", 9), Steam(Friday.AddDays(2), 6m, "USD")], new FirstOwnClose(Friday.AddDays(4), 5.5m), out _);

        Assert.Equal([(5m, 9), (5m, 9), (6m, 0), (6m, 0)], days.Select(day => (day.Price, day.TotalQuantity)));
        Assert.Equal(Enumerable.Range(0, 4).Select(Friday.AddDays), days.Select(day => day.PriceDate));
    }

    [Fact]
    public void A_point_without_a_usable_rate_is_left_out_and_counted()
    {
        // Before the first rate, more than 10 days after the last one, and a currency without rates.
        var late = Friday.AddDays(14);
        var days = Create(
            [Steam(Friday.AddDays(-2), 1m, "EUR"), Steam(late, 1m, "EUR"), Steam(late.AddDays(1), 1m, "UAH"), CsFloat(late, 3m)], new FirstOwnClose(late.AddDays(1), 3m), out var unconverted);

        Assert.Equal((late, 3m), (Assert.Single(days).PriceDate, days[0].Price));
        Assert.Equal(3, unconverted);
    }

    [Fact]
    public void The_fragment_holds_the_schedule_and_the_settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "HistoryBackcastJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(3600, schedule.IntervalSeconds);
        var options = configuration.GetSection(HistoryBackcastJobOptions.SectionName).Get<HistoryBackcastJobOptions>()!;
        Assert.Equal(Priority, options.SourcePriority);
        Assert.Equal(365, options.MaximumDays);
    }

    private static BackcastSourcePoint Steam(DateOnly day, decimal price, string currency, int? volume = null) =>
        new(1, "SteamListingHistory", day, SourcePriceKind.MedianSale, price, currency, volume);

    private static BackcastSourcePoint CsFloat(DateOnly day, decimal price) =>
        new(1, "CsFloatHistory", day, SourcePriceKind.AverageSale, price, "USD", null);

    private static HistoryBackcastJobOptions CreateOptions()
    {
        var options = new HistoryBackcastJobOptions { MaximumRateAgeDays = 10, MaximumAnchorDistanceDays = 7, MaximumScaleFactor = 5m };
        foreach (var source in Priority)
        {
            options.SourcePriority.Add(source);
        }

        return options;
    }

    private static IReadOnlyList<BackcastDay> Create(IReadOnlyList<BackcastSourcePoint> points, FirstOwnClose? firstOwnClose, out int unconverted) =>
        HistoryBackcastSeries.Create(1, points, firstOwnClose, Friday.AddDays(5), Rates, Options, out unconverted);
}
