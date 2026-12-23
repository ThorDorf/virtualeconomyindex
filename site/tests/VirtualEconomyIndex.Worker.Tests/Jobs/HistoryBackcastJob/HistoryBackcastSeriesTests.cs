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
    private static readonly string[] Priority = ["SteamListingHistory", "CsFloatHistory", "RuneScapeWiki", "RuneScape3Wiki", "PathOfExile", "PathOfExile2", "DataWars2", "RelicsRun", "TcgCsv"];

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

        var median = HistoryBackcastSeries.Create(1, prices.Select((price, index) => Steam(Friday.AddDays(index), price, "USD", index)), close, close.Day, Rates, options, out _);
        var average = HistoryBackcastSeries.Create(1, prices.Select((price, index) => CsFloat(Friday.AddDays(index), price)), close, close.Day, Rates, options, out _);

        Assert.Equal([10m, 10m, 80m, 80m, 12m, 12m], median.Select(day => day.Price));
        Assert.Equal([0, 1, 2, 3, 4, 5], median.Select(day => day.TotalQuantity));
        Assert.Equal([10m, 45m, 12m, 12m, 12m, 12m], average.Select(day => day.Price));
    }

    [Fact]
    public void A_source_may_have_its_own_window_and_a_last_day_further_back()
    {
        var options = CreateOptions();
        var close = new FirstOwnClose(Friday.AddDays(20), 12m);
        BackcastSourcePoint[] points = [CsFloat(Friday, 12m), CsFloat(Friday.AddDays(1), 90m), CsFloat(Friday.AddDays(2), 12m)];

        Assert.Empty(HistoryBackcastSeries.Create(1, points, close, close.Day, Rates, options, out _));

        options.SourceRules["CsFloatHistory"] = new HistoryBackcastSourceRule { WindowDays = 3, MaximumAnchorDistanceDays = 30 };
        var days = HistoryBackcastSeries.Create(1, points, close, close.Day, Rates, options, out _);

        // The middle of the last two days is 51, so the level of our own close is 12 / 51 of the source.
        Assert.Equal(20, days.Count);
        Assert.Equal([12m, 2.8235m, 12m], days.Take(3).Select(day => day.Price));
        Assert.Equal(12m, days[^1].Price);
    }

    [Fact]
    public void The_averages_of_a_games_own_exchange_keep_every_move()
    {
        var rates = new Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> { [SourcePriceDaily.GameCurrencyCode] = [] };
        decimal[] prices = [62m, 80m, 311m, 290m, 300m];
        var points = prices.Select((price, index) =>
            new BackcastSourcePoint(1, "PathOfExile", Friday.AddDays(index), SourcePriceKind.AverageSale, price, SourcePriceDaily.GameCurrencyCode, null));

        var days = HistoryBackcastSeries.Create(1, points, new FirstOwnClose(Friday.AddDays(4), 300m), Friday.AddDays(5), rates, Options, out _);

        Assert.Equal([62m, 80m, 311m, 290m], days.Select(day => day.Price));

        // Sales above the offers we show: with a rule for the source, the graph meets our own first close (150 / 300).
        var options = CreateOptions();
        options.SourceRules["PathOfExile"] = new HistoryBackcastSourceRule { WindowDays = 1, MaximumAnchorDistanceDays = 7 };
        var scaled = HistoryBackcastSeries.Create(1, points, new FirstOwnClose(Friday.AddDays(4), 150m), Friday.AddDays(5), rates, options, out _);
        Assert.Equal([31m, 40m, 155.5m, 145m], scaled.Select(day => day.Price));
    }

    [Fact]
    public void An_item_that_seldom_sells_takes_its_median_from_the_sales_before_and_after()
    {
        // A knife that sells once a week, and one sale for the price of a sticker; from the sixth sale on it really is dearer.
        var options = CreateOptions();
        options.MedianSaleWindowDays = 5;
        options.MinimumNeighbourPrices = 2;
        decimal[] prices = [440m, 440m, 1.6m, 440m, 440m, 600m, 600m, 600m, 600m];
        var points = prices.Select((price, index) => Steam(Friday.AddDays(index * 7), price, "USD")).ToList();
        var close = new FirstOwnClose(Friday.AddDays(57), 600m);

        var days = HistoryBackcastSeries.Create(1, points, close, close.Day, Rates, options, out _);

        Assert.Equal([440m, 440m, 440m, 440m, 440m, 600m, 600m, 600m, 600m], days.Where((_, index) => index % 7 == 0).Select(day => day.Price));
    }

    [Fact]
    public void A_price_of_the_games_own_exchange_far_from_its_neighbours_is_left_out_and_a_lasting_move_stays()
    {
        var options = CreateOptions();
        options.MaximumOutlierFactor = 2m;
        decimal[] prices = [100m, 104m, 9000m, 103m, 1m, 101m, 100m, 300m, 310m, 305m, 300m];
        var points = prices.Select((price, index) =>
            new BackcastSourcePoint(1, "RuneScapeWiki", Friday.AddDays(index), SourcePriceKind.AverageSale, price, SourcePriceDaily.GameCurrencyCode, null));

        var days = HistoryBackcastSeries.Create(1, points, null, Friday.AddDays(11), Rates, options, out _);

        Assert.Equal([100m, 104m, 104m, 103m, 103m, 101m, 100m, 300m, 310m, 305m, 300m], days.Select(day => day.Price));
    }

    /// <summary>As while an import still runs: a line over the days that it has not reached would end in a jump to our own price.</summary>
    [Theory]
    [InlineData(new[] { 0, 1, 2 }, 15, new int[0])]
    [InlineData(new[] { 0, 1, 12, 13 }, 15, new[] { 12, 13, 14 })]
    [InlineData(new[] { 0, 8, 10 }, 12, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })]
    public void The_history_of_the_games_own_exchange_starts_after_the_last_long_gap(int[] pricedDays, int ownCloseDay, int[] expectedDays)
    {
        var options = CreateOptions();
        options.MaximumGapDays = 7;
        var points = pricedDays.Select(day => new BackcastSourcePoint(1, "PathOfExile", Friday.AddDays(day), SourcePriceKind.AverageSale, 100m + day, SourcePriceDaily.GameCurrencyCode, null));

        var days = HistoryBackcastSeries.Create(1, points, new FirstOwnClose(Friday.AddDays(ownCloseDay), 300m), Friday.AddDays(ownCloseDay), Rates, options, out _);

        Assert.Equal(expectedDays.Select(day => Friday.AddDays(day)), days.Select(day => day.PriceDate));
    }

    [Fact]
    public void A_source_with_too_few_prices_gives_no_history()
    {
        var options = CreateOptions();
        options.MinimumPriceDays = 3;
        var points = Enumerable.Range(0, 3).Select(index => Steam(Friday.AddDays(index), 5m, "USD")).ToList();
        var close = new FirstOwnClose(Friday.AddDays(3), 5m);

        Assert.Empty(HistoryBackcastSeries.Create(1, points.Take(2), close, close.Day, Rates, options, out _));
        Assert.Equal(3, HistoryBackcastSeries.Create(1, points, close, close.Day, Rates, options, out _).Count);
    }

    [Fact]
    public void A_source_with_few_days_gives_way_to_one_with_many_but_is_used_when_no_other_fits()
    {
        var options = CreateOptions();
        options.MinimumShareOfDaysPercent = 50;
        var close = new FirstOwnClose(Friday.AddDays(4), 5m);
        BackcastSourcePoint[] steam = [Steam(Friday, 9m, "USD"), Steam(Friday.AddDays(4), 5m, "USD")];
        var csFloat = Enumerable.Range(0, 5).Select(index => CsFloat(Friday.AddDays(index), index == 4 ? 5m : 6m)).ToList();

        Assert.All(HistoryBackcastSeries.Create(1, [.. steam, .. csFloat], close, close.Day, Rates, options, out _), day => Assert.Equal(6m, day.Price));
        Assert.All(HistoryBackcastSeries.Create(1, [.. steam, .. csFloat.Take(4)], close, close.Day, Rates, options, out _), day => Assert.Equal(9m, day.Price));
        Assert.All(HistoryBackcastSeries.Create(1, steam, close, close.Day, Rates, options, out _), day => Assert.Equal(9m, day.Price));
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

        var days = HistoryBackcastSeries.Create(1, hasSteam ? [.. steam, .. csFloat] : csFloat, close, close.Day, Rates, options, out _);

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
        Assert.Equal((3, 2m, 5, 10), (options.MinimumNeighbourPrices, options.MaximumOutlierFactor, options.OutlierNeighbourPrices, options.MinimumPriceDays));
        Assert.Equal(7, options.MaximumGapDays);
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
