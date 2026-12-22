using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HistoryBackcastJob;

public sealed class HistoryBackcastSeriesTests
{
    private static readonly DateOnly Friday = new(2026, 11, 6);
    private static readonly string[] Priority = ["SteamListingHistory", "CsFloatHistory"];

    private static readonly Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> Rates = new()
    {
        ["EUR"] = [(Friday.AddDays(-1), 0.5m), (Friday, 0.8m), (Friday.AddDays(3), 0.9m)],
    };

    [Fact]
    public void A_euro_point_is_converted_at_its_own_days_rate_and_a_weekend_at_the_most_recent_earlier_one()
    {
        var days = Create([Steam(Friday.AddDays(-1), 10m, "EUR"), Steam(Friday, 10m, "EUR"), Steam(Friday.AddDays(1), 10m, "EUR")], Friday.AddDays(1), out var unconverted);

        Assert.Equal([20m, 12.5m, 12.5m], days.Select(day => day.Price));
        Assert.Equal(0, unconverted);
    }

    [Fact]
    public void Steam_wins_on_a_day_both_have_and_the_other_source_fills_its_gaps()
    {
        var days = Create([CsFloat(Friday, 7m), Steam(Friday, 5m, "USD"), CsFloat(Friday.AddDays(1), 8m)], Friday.AddDays(1), out _);

        Assert.Equal([5m, 8m], days.Select(day => day.Price));
    }

    [Fact]
    public void A_day_without_a_point_repeats_the_day_before_up_to_the_last_day()
    {
        var days = Create([Steam(Friday, 5m, "USD", 9), Steam(Friday.AddDays(2), 6m, "USD")], Friday.AddDays(3), out _);

        Assert.Equal([(5m, 9), (5m, 9), (6m, 0), (6m, 0)], days.Select(day => (day.Price, day.TotalQuantity)));
        Assert.Equal(Enumerable.Range(0, 4).Select(Friday.AddDays), days.Select(day => day.PriceDate));
    }

    [Fact]
    public void A_point_after_the_last_day_is_left_out()
    {
        Assert.Empty(Create([Steam(Friday, 5m, "USD")], Friday.AddDays(-1), out _));
    }

    [Fact]
    public void A_point_without_a_usable_rate_is_left_out_and_the_next_source_is_used()
    {
        // Before the first rate, more than 10 days after the last one, and a currency without rates.
        var late = Friday.AddDays(14);
        var days = Create([Steam(Friday.AddDays(-2), 1m, "EUR"), Steam(late, 1m, "EUR"), CsFloat(late, 3m), Steam(late.AddDays(1), 1m, "UAH")], late, out var unconverted);

        Assert.Equal((late, 3m), (Assert.Single(days).PriceDate, days[0].Price));
        Assert.Equal(2, unconverted);
    }

    [Fact]
    public void The_fragment_holds_the_schedule_and_the_settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "HistoryBackcastJob");
        Assert.False(schedule.Enabled); // Off until source prices are scaled to our own closes: raw ones would show as false price moves.
        Assert.Equal(3600, schedule.IntervalSeconds);
        var options = configuration.GetSection(HistoryBackcastJobOptions.SectionName).Get<HistoryBackcastJobOptions>()!;
        Assert.Equal(Priority, options.SourcePriority);
        Assert.Equal(365, options.MaximumDays);
    }

    private static BackcastSourcePoint Steam(DateOnly day, decimal price, string currency, int? volume = null) =>
        new(1, "SteamListingHistory", day, SourcePriceKind.MedianSale, price, currency, volume);

    private static BackcastSourcePoint CsFloat(DateOnly day, decimal price) =>
        new(1, "CsFloatHistory", day, SourcePriceKind.AverageSale, price, "USD", null);

    private static IReadOnlyList<BackcastDay> Create(IReadOnlyList<BackcastSourcePoint> points, DateOnly lastDay, out int unconverted) =>
        HistoryBackcastSeries.Create(1, points, Priority, Rates, 10, lastDay, out unconverted);
}
