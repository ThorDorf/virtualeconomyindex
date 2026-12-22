using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DemandScoreJob;

/// <summary>The scoring of one game, the options and the fragment of <c>DemandScoreJob</c> (ING-041, rule 3).</summary>
public sealed class DemandScoreCalculatorTests
{
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public void The_fragment_runs_the_job_daily_at_0445_and_holds_the_documented_values()
    {
        var configuration = Fragment();

        var schedule = JobScheduleReader.Read(configuration, "DemandScoreJob");
        var options = configuration.GetSection(DemandScoreJobOptions.SectionName).Get<DemandScoreJobOptions>()!;

        Assert.True(schedule.Enabled);
        Assert.True(schedule.RunAtStartup); // The first cohort takes its pages in the order of these scores.
        Assert.Equal(new TimeOnly(4, 45), schedule.DailyAtUtc);
        Assert.Null(schedule.IntervalSeconds);
        Assert.Equal((0.40m, 0.25m, 0.20m, 0.15m), (options.Weights.TradingVolume, options.Weights.ListingCount, options.Weights.MedianPrice, options.Weights.Recency));
        Assert.Equal((30, 90), (options.VolumeWindowDays, options.RecencyDays));
        var expectedTiers = new Dictionary<string, int>
        {
            ["ItemList"] = 9,
            ["Container"] = 8,
            ["Collection"] = 7,
            ["Index"] = 6,
            ["Movers"] = 6,
            ["Marketplace"] = 5,
            ["MarketplaceComparison"] = 4,
            ["Item"] = 3,
            ["Variant"] = 1,
        };
        Assert.Equal(expectedTiers.OrderBy(pair => pair.Key), options.EntryTiers.OrderBy(pair => pair.Key));
        Assert.Empty(options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)));
    }

    [Fact]
    public void Weights_that_do_not_add_up_to_one_are_rejected()
    {
        var options = new DemandScoreJobOptions { Weights = new DemandScoreWeights { TradingVolume = 0.5m } };

        var failure = Assert.Single(options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)));

        Assert.Contains("add up to 1", failure.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_tier_of_a_scored_page_type_and_an_unknown_page_type_are_rejected()
    {
        var options = new DemandScoreJobOptions();
        options.EntryTiers.Remove("Variant");
        options.EntryTiers["Nonsense"] = 2;

        var failures = options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)).Select(failure => failure.ErrorMessage).ToList();

        Assert.Contains(failures, message => message!.Contains("'Variant'", StringComparison.Ordinal));
        Assert.Contains(failures, message => message!.Contains("'Nonsense'", StringComparison.Ordinal));
    }

    [Fact]
    public void A_container_outranks_every_item_through_its_tier()
    {
        // One container whose item has no sales at all, and items with the highest figures possible.
        var inputs = new DemandScoreGameInputs(
            [
                Variant(1, 10, null, 100m, 100m, 100m, new DateOnly(2026, 12, 1)),
                Variant(2, 20, null, 50m, 50m, 50m, new DateOnly(2026, 12, 1)),
                Variant(3, 30, container: 7, volume: 0m, listings: 0m, price: 0m, releasedOn: null),
            ],
            false);

        var result = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        var container = result.Rows.Single(row => row.PageType == "Container");
        var bestItem = result.Rows.Where(row => row.PageType == "Item").MaxBy(row => row.ReleasePriority)!;
        Assert.True(container.ReleasePriority > bestItem.ReleasePriority);
        Assert.Equal(7, container.EntityIdentifier);
        Assert.True(container.ReleasePriority is >= 8_000_000 and <= 9_000_000);
        Assert.Equal(1m, result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 10).Score);
    }

    [Fact]
    public void Release_priority_is_tier_times_a_million_plus_the_rounded_score_times_a_million()
    {
        var inputs = new DemandScoreGameInputs([Variant(1, 10, null, 5m, 5m, 5m, null), Variant(2, 20, null, 9m, 9m, 9m, null)], false);

        var result = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        var low = result.Rows.Single(row => row.PageType == "Variant" && row.EntityIdentifier == 1);
        Assert.Equal(0.425m, low.Score); // 0.5 of each percentile: 0.85 x 0.5
        Assert.Equal(1_000_000 + 425_000, low.ReleasePriority);
        var item = result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 20);
        Assert.Equal(3_000_000 + 850_000, item.ReleasePriority); // every percentile 1: 0.85
    }

    [Fact]
    public void An_item_takes_the_sums_of_its_variants_and_the_price_of_its_default_variant()
    {
        // Item 10 has two variants, 1 (default, price 10) and 2 (price 500); item 20 has one variant with price 40.
        var inputs = new DemandScoreGameInputs(
            [
                Variant(1, 10, null, 1m, 1m, 10m, null, defaultVariant: 1),
                Variant(2, 10, null, 1m, 1m, 500m, null, defaultVariant: 1),
                Variant(3, 20, null, 1m, 1m, 40m, null, defaultVariant: 3),
            ],
            false);

        var result = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        // Volume and listings: item 10 has 2, item 20 has 1. Price percentile: item 10 (10) is below item 20 (40).
        var first = result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 10);
        var second = result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 20);
        Assert.Equal((0.40m * 1m) + (0.25m * 1m) + (0.20m * 0.5m), first.Score);
        Assert.Equal((0.40m * 0.5m) + (0.25m * 0.5m) + (0.20m * 1m), second.Score);
    }

    [Fact]
    public void Recency_adds_its_weight_on_the_boundary_day_only()
    {
        var inputs = new DemandScoreGameInputs(
            [
                Variant(1, 10, null, 1m, 1m, 1m, new DateOnly(2026, 10, 3)),
                Variant(2, 20, null, 1m, 1m, 1m, new DateOnly(2026, 10, 2)),
            ],
            false);

        var result = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        var recent = result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 10);
        var older = result.Rows.Single(row => row.PageType == "Item" && row.EntityIdentifier == 20);
        Assert.Equal(older.Score + 0.15m, recent.Score);
    }

    [Fact]
    public void Pages_without_volume_data_are_counted_and_the_percentile_scores_are_reported()
    {
        var inputs = new DemandScoreGameInputs(
            [Variant(1, 10, null, 0m, 3m, 1m, null), Variant(2, 20, null, 4m, 3m, 1m, null)],
            true);

        var result = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        Assert.Equal(2, result.PagesWithoutVolumeData); // variant 1 and item 10
        Assert.Equal(4, result.Rows.Count);
        Assert.True(result.ScoreAtNinetiethPercentile >= result.ScoreAtMedian);
    }

    [Fact]
    public void A_game_without_variants_gives_no_rows()
    {
        var result = DemandScoreCalculator.Calculate(new DemandScoreGameInputs([], true), new DemandScoreJobOptions(), Today);

        Assert.Empty(result.Rows);
        Assert.Equal(0, result.PagesWithoutVolumeData);
        Assert.Equal(0m, result.ScoreAtMedian);
    }

    [Fact]
    public void The_same_inputs_give_the_same_scores()
    {
        var inputs = new DemandScoreGameInputs(
            [Variant(1, 10, null, 4m, 3m, 8m, new DateOnly(2026, 12, 20)), Variant(2, 20, null, 2m, 9m, 1m, null), Variant(3, 30, 5, 7m, 1m, 3m, null)],
            false);

        var first = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);
        var second = DemandScoreCalculator.Calculate(inputs, new DemandScoreJobOptions(), Today);

        Assert.Equal(first.Rows, second.Rows);
    }

    private static DemandScoreVariantInput Variant(
        int variant, int item, int? container, decimal volume, decimal listings, decimal price, DateOnly? releasedOn, int? defaultVariant = null) =>
        new(variant, item, defaultVariant ?? variant, container, releasedOn, volume, listings, price);

    private static IConfiguration Fragment() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.DemandScoreJob.json"), optional: false)
        .Build();
}
