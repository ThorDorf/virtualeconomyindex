using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HistoryBackcastJob;

public sealed class HistoryBackcastSeriesTests
{
    private static readonly DateOnly Friday = new(2026, 11, 6);
    private static readonly string[] Priority = ["SteamListingHistory", "CsFloatHistory", "RuneScapeWiki", "RuneScape3Wiki", "PathOfExile", "PathOfExile2"];

    private static readonly Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> Rates = new()
    {
        [SourcePriceDaily.GameCurrencyCode] = [],
        ["EUR"] = [(Friday.AddDays(-1), 0.5m), (Friday, 0.8m), (Friday.AddDays(3), 0.9m)],
    };

    private static readonly HistoryBackcastJobOptions Options = CreateOptions();

    [Fact]
    public void A_series_is_scaled_to_the_first_own_close()
    {
        // Steam sits a quarter above the own close.
        var days = Create(
            [Steam(Friday.AddDays(-1), 20m, "USD", 9), Steam(Friday, 12.5m, "USD"), Steam(Friday.AddDays(1), 12.5m, "USD"), Steam(Friday.AddDays(2), 12.5m, "USD")],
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

    [Theory]
    [InlineData("RuneScape3Wiki")]
    [InlineData("PathOfExile2")]
    public void A_steep_rise_on_a_games_own_exchange_stays_as_it_was(string sourceName)
    {
        // A Divine Orb rose from 62 to 311 in ten days; the median of 15 days would show it nearly flat.
        decimal[] prices = [62m, 70m, 81m, 97m, 120m, 149m, 183m, 220m, 266m, 311m];
        var points = prices.Select((price, index) => new BackcastSourcePoint(
            1, sourceName, Friday.AddDays(index), SourcePriceKind.AverageSale, price, SourcePriceDaily.GameCurrencyCode, 3)).ToList();
        var options = CreateOptions();
        options.AverageSaleWindowDays = 15;

        var days = HistoryBackcastSeries.Create(1, points, new FirstOwnClose(Friday.AddDays(10), 320m), Friday.AddDays(20), Rates, options, out _);

        Assert.Equal(prices, days.Select(day => day.Price));
    }

    [Fact]
    public void One_source_gives_the_whole_series()
    {
        var days = Create(
            [CsFloat(Friday, 7m), Steam(Friday, 5m, "USD"), CsFloat(Friday.AddDays(1), 8m), Steam(Friday.AddDays(2), 6m, "USD")], new FirstOwnClose(Friday.AddDays(2), 6m), out _);

        Assert.Equal([5m, 5m], days.Select(day => day.Price));
    }

    [Fact]
    public void A_source_without_a_price_near_the_first_own_close_or_far_from_it_gives_way_to_the_next()
    {
        var close = new FirstOwnClose(Friday, 9.5m);

        Assert.Equal([9m], Create([Steam(Friday.AddDays(-8), 10m, "USD"), CsFloat(Friday.AddDays(-1), 9m), CsFloat(Friday, 9.5m)], close, out _).Select(day => day.Price));
        Assert.Equal([9m], Create([Steam(Friday.AddDays(-1), 51m, "USD"), CsFloat(Friday.AddDays(-1), 9m), CsFloat(Friday, 9.5m)], close, out _).Select(day => day.Price));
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
        var days = Create([Steam(Friday, 5m, "USD", 9), Steam(Friday.AddDays(2), 6m, "USD")], new FirstOwnClose(Friday.AddDays(4), 6m), out _);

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
    public void A_price_is_the_median_of_the_days_around_it_and_more_days_count_for_a_source_of_averages()
    {
        var options = CreateOptions();
        options.MedianSaleWindowDays = 3;
        options.AverageSaleWindowDays = 5;
        decimal[] prices = [10m, 10m, 90m, 80m, 12m, 12m, 12m];
        var close = new FirstOwnClose(Friday.AddDays(6), 12m);

        var median = HistoryBackcastSeries.Create(1, prices.Select((price, index) => Steam(Friday.AddDays(index), price, "USD", index)), close, Rates, options, out _);
        var average = HistoryBackcastSeries.Create(1, prices.Select((price, index) => CsFloat(Friday.AddDays(index), price)), close, Rates, options, out _);

        Assert.Equal([10m, 10m, 80m, 80m, 12m, 12m], median.Select(day => day.Price));
        Assert.Equal([0, 1, 2, 3, 4, 5], median.Select(day => day.TotalQuantity));
        Assert.Equal([10m, 45m, 12m, 12m, 12m, 12m], average.Select(day => day.Price));
    }

    [Fact]
    public void A_source_with_few_days_gives_way_to_one_with_many_but_is_used_when_no_other_fits()
    {
        var options = CreateOptions();
        options.MinimumShareOfDaysPercent = 50;
        var close = new FirstOwnClose(Friday.AddDays(4), 5m);
        BackcastSourcePoint[] steam = [Steam(Friday, 9m, "USD"), Steam(Friday.AddDays(4), 5m, "USD")];
        var csFloat = Enumerable.Range(0, 5).Select(index => CsFloat(Friday.AddDays(index), index == 4 ? 5m : 6m)).ToList();

        Assert.All(HistoryBackcastSeries.Create(1, [.. steam, .. csFloat], close, Rates, options, out _), day => Assert.Equal(6m, day.Price));
        Assert.All(HistoryBackcastSeries.Create(1, [.. steam, .. csFloat.Take(4)], close, Rates, options, out _), day => Assert.Equal(9m, day.Price));
        Assert.All(HistoryBackcastSeries.Create(1, steam, close, Rates, options, out _), day => Assert.Equal(9m, day.Price));
    }

    /// <summary>
    /// The real prices of AK-47 | Redline (Field-Tested) of 22 December 2026, with the settings of the site. CSFloat's daily average jumped between
    /// 34 and 143 dollars, because single items were sold with rare stickers, while the item itself cost about 22.
    /// </summary>
    [Theory]
    [InlineData(true, 1.10)]
    [InlineData(false, 1.15)]
    public void The_real_series_of_a_sticker_item_has_no_false_jump(bool hasSteam, double largestMove)
    {
        var options = ReadFragment().GetSection(HistoryBackcastJobOptions.SectionName).Get<HistoryBackcastJobOptions>()!;
        using var fixture = JsonDocument.Parse(File.ReadAllText(FixtureFile("ak-47-redline-field-tested-2026-12-22.json")));
        var steam = ReadPoints(fixture, "steamMedianSale").Select(point => Steam(point.Day, point.Price, "USD", point.Volume)).ToList();
        var csFloat = ReadPoints(fixture, "csFloatAverageSale").Select(point => CsFloat(point.Day, point.Price)).ToList();
        var close = new FirstOwnClose(new DateOnly(2026, 12, 20), 22.17m);

        var days = HistoryBackcastSeries.Create(1, hasSteam ? [.. steam, .. csFloat] : csFloat, close, Rates, options, out _);

        Assert.Equal(new DateOnly(2026, 8, 24), days[0].PriceDate);
        Assert.Equal(new DateOnly(2026, 12, 19), days[^1].PriceDate);
        Assert.All(days.Zip(days.Skip(1)), pair => Assert.InRange((double)(pair.Second.Price / pair.First.Price), 1 / largestMove, largestMove));
        Assert.InRange(days.TakeLast(30).Max(day => day.Price), 22m, 27m);
        Assert.InRange(days.TakeLast(1).Single().Price, 21m, 24m);
    }

    [Fact]
    public void The_fragment_holds_the_schedule_and_the_settings()
    {
        var configuration = ReadFragment();

        var schedule = JobScheduleReader.Read(configuration, "HistoryBackcastJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(900, schedule.IntervalSeconds);
        var options = configuration.GetSection(HistoryBackcastJobOptions.SectionName).Get<HistoryBackcastJobOptions>()!;
        Assert.Equal(Priority, options.SourcePriority);
        Assert.Equal(365, options.MaximumDays);
        Assert.Equal((5, 15, 50), (options.MedianSaleWindowDays, options.AverageSaleWindowDays, options.MinimumShareOfDaysPercent));
    }

    private static IConfigurationRoot ReadFragment() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"), optional: false)
        .Build();

    private static string FixtureFile(string name, [CallerFilePath] string sourceFilePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFilePath)!, "Fixtures", name);

    private static IEnumerable<(DateOnly Day, decimal Price, int Volume)> ReadPoints(JsonDocument fixture, string name) =>
        fixture.RootElement.GetProperty(name).EnumerateArray().Select(point => (
            DateOnly.ParseExact(point.GetProperty("day").GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            point.GetProperty("price").GetDecimal(),
            point.GetProperty("volume").GetInt32()));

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
