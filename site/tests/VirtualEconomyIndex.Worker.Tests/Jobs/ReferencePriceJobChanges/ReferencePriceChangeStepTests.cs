using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJobChanges;

/// <summary>The selection, calculation and refresh rules of <see cref="ReferencePriceChangeStep"/> on a fake store (ING-031).</summary>
public sealed class ReferencePriceChangeStepTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // AK-47 Redline (Field-Tested) in the sample data: price 31.65 from 4 marketplaces, 165 listed, spread 4.3760,
    // 20 sales in 24 hours; 24 hours ago 31.40, 7 days ago 30.10, 30 days ago 33.00.
    private static readonly ReferencePriceCurrentRow Pinned = new(1, 31.65m, 165, 4, 4.3760m);

    [Fact]
    public void The_step_runs_at_order_100()
    {
        Assert.Equal(100, Harness.Create().Step.Order);
    }

    [Fact]
    public void Each_change_is_the_price_over_the_earlier_value_minus_one_in_percent()
    {
        var row = ReferencePriceChangeStep.Calculate(1, Pinned, 31.40m, 30.10m, 33.00m, 20m);

        // 31.65 / 31.40 - 1 = 0.79617...; 31.65 / 30.10 - 1 = 5.14950...; 31.65 / 33.00 - 1 = -4.09090...
        Assert.Equal(0.7962m, Math.Round(row.ChangePercent24Hours!.Value, 4));
        Assert.Equal(5.1495m, Math.Round(row.ChangePercent7Days!.Value, 4));
        Assert.Equal(-4.0909m, Math.Round(row.ChangePercent30Days!.Value, 4));
    }

    [Fact]
    public void The_liquidity_score_of_the_pinned_variant_is_70()
    {
        // V = log10(21) / log10(101) = 0.6597; L = log10(166) / log10(501) = 0.8223; M = 4 / 8 = 0.5; S = 1 - 4.376 / 30 = 0.8541.
        // round(100 * (0.40 * 0.6597 + 0.30 * 0.8223 + 0.20 * 0.5 + 0.10 * 0.8541)) = round(69.60) = 70.
        Assert.Equal((byte)70, ReferencePriceChangeStep.Calculate(1, Pinned, 31.40m, 30.10m, 33.00m, 20m).LiquidityScore);
    }

    [Fact]
    public void Unavailable_volume_moves_its_weight_to_listings()
    {
        // round(100 * (0.70 * 0.8223 + 0.20 * 0.5 + 0.10 * 0.8541)) = round(76.10) = 76.
        Assert.Equal((byte)76, ReferencePriceChangeStep.Calculate(1, Pinned, null, null, null, null).LiquidityScore);
    }

    [Fact]
    public void A_missing_earlier_value_gives_a_null_change_and_no_value_is_interpolated()
    {
        var row = ReferencePriceChangeStep.Calculate(1, Pinned, null, 30.10m, null, 20m);

        Assert.Null(row.ChangePercent24Hours);
        Assert.NotNull(row.ChangePercent7Days);
        Assert.Null(row.ChangePercent30Days);
    }

    [Fact]
    public void A_variant_without_a_price_gets_null_changes_and_a_null_score()
    {
        var unpriced = new ReferencePriceCurrentRow(2, null, 0, 0, null);

        Assert.Equal(new ReferencePriceChangeRow(2, null, null, null, null), ReferencePriceChangeStep.Calculate(2, unpriced, 1m, 1m, 1m, 5m));
        Assert.Equal(new ReferencePriceChangeRow(3, null, null, null, null), ReferencePriceChangeStep.Calculate(3, null, 1m, 1m, 1m, 5m));
    }

    [Fact]
    public async Task The_step_reads_the_hour_24_hours_back_and_the_days_7_and_30_back()
    {
        var harness = Harness.Create();
        harness.Store.Current[1] = Pinned;
        harness.Store.Hourly[1] = 31.40m;
        harness.Store.DailyByDaysAgo[(1, 7)] = 30.10m;
        harness.Store.DailyByDaysAgo[(1, 30)] = 33.00m;
        harness.Store.Volumes[1] = 20m;
        harness.Store.LastFullRefresh = Now;

        await harness.Step.ExecuteAsync([1], isFullRun: false, CancellationToken.None);

        Assert.Equal([Now.AddHours(-24)], harness.Store.HourlyCutoffs);
        Assert.Equal([new DateOnly(2026, 12, 25), new DateOnly(2026, 12, 2)], harness.Store.DailyDates);
        var row = Assert.Single(harness.Store.Updated);
        Assert.Equal(1, row.VariantIdentifier);
        Assert.Equal((byte)70, row.LiquidityScore);
        Assert.Equal(5.1495m, Math.Round(row.ChangePercent7Days!.Value, 4));
    }

    [Fact]
    public async Task A_card_shows_no_change_that_one_sale_made_and_another_game_keeps_it()
    {
        var harness = Harness.Create();
        AddPriced(harness.Store, 1, 2);
        harness.Store.DailyByDaysAgo[(1, 30)] = harness.Store.DailyByDaysAgo[(2, 30)] = 2m;
        harness.Store.DailyByDaysAgo[(1, 7)] = harness.Store.DailyByDaysAgo[(2, 7)] = 9m;
        harness.Store.TradingCardCloses[1] = [2m, 2m, 9m, 9m];

        await harness.Step.ExecuteAsync([1, 2], isFullRun: true, CancellationToken.None);

        Assert.Equal([null, 400m], harness.Store.Updated.Select(row => row.ChangePercent30Days));
        Assert.Equal([11.1111m, 11.1111m], harness.Store.Updated.Select(row => row.ChangePercent7Days));
    }

    [Fact]
    public async Task Only_the_recomputed_variants_are_handled_while_the_last_full_refresh_is_recent()
    {
        var harness = Harness.Create();
        AddPriced(harness.Store, 1, 2, 3);
        harness.Store.LastFullRefresh = Now.AddMinutes(-59);

        await harness.Step.ExecuteAsync([2], isFullRun: false, CancellationToken.None);

        Assert.Equal([2], harness.Store.Updated.Select(row => row.VariantIdentifier));
        Assert.Equal(0, harness.Store.WriteRefreshCount);
        Assert.Equal(Now.AddMinutes(-59), harness.Store.LastFullRefresh);
    }

    [Fact]
    public async Task Every_priced_variant_is_handled_when_the_last_full_refresh_is_older_than_the_refresh_interval()
    {
        var harness = Harness.Create();
        AddPriced(harness.Store, 1, 2, 3);
        harness.Store.Current[4] = new ReferencePriceCurrentRow(4, null, 0, 0, null);
        harness.Store.LastFullRefresh = Now.AddMinutes(-60);

        await harness.Step.ExecuteAsync([2], isFullRun: false, CancellationToken.None);

        Assert.Equal([1, 2, 3], harness.Store.Updated.Select(row => row.VariantIdentifier).Distinct().Order());
        Assert.Equal(Now, harness.Store.LastFullRefresh);
    }

    [Fact]
    public async Task Every_priced_variant_is_handled_when_there_was_never_a_full_refresh()
    {
        var harness = Harness.Create();
        AddPriced(harness.Store, 1, 2);

        await harness.Step.ExecuteAsync([], isFullRun: false, CancellationToken.None);

        Assert.Equal([1, 2], harness.Store.Updated.Select(row => row.VariantIdentifier).Order());
        Assert.Equal(Now, harness.Store.LastFullRefresh);
    }

    [Fact]
    public async Task A_full_run_handles_its_batch_and_records_the_refresh_without_reading_all_priced_variants()
    {
        var harness = Harness.Create();
        AddPriced(harness.Store, 1, 2, 3);

        await harness.Step.ExecuteAsync([1, 2], isFullRun: true, CancellationToken.None);

        Assert.Equal([1, 2], harness.Store.Updated.Select(row => row.VariantIdentifier));
        Assert.Equal(Now, harness.Store.LastFullRefresh);
    }

    [Fact]
    public async Task A_rule_of_the_game_hides_rises_that_are_too_large_and_every_change_of_a_rarely_traded_item()
    {
        var harness = Harness.Create(changeRules: new() { ["sample"] = new() { MaximumChangePercent = 300 } });
        AddPriced(harness.Store, 1, 2, 3);
        foreach (var variant in new[] { 1, 2, 3 })
        {
            harness.Store.DailyByDaysAgo[(variant, 7)] = 2m;
            harness.Store.DailyByDaysAgo[(variant, 30)] = 8m;
        }

        // The price is 10: up 400 percent in a week and 25 percent in a month. Variant 3 belongs to a game without a rule.
        harness.Store.TradedEnough[1] = true;
        harness.Store.TradedEnough[2] = false;

        await harness.Step.ExecuteAsync([1, 2, 3], isFullRun: true, CancellationToken.None);

        Assert.Equal([(1, null, 25m), (2, null, null), (3, 400m, 25m)], harness.Store.Updated.Select(row => (row.VariantIdentifier, row.ChangePercent7Days, row.ChangePercent30Days)));
    }

    [Fact]
    public async Task The_statement_count_does_not_grow_with_the_batch_size()
    {
        var small = Harness.Create();
        var large = Harness.Create();
        small.Store.LastFullRefresh = Now;
        large.Store.LastFullRefresh = Now;
        AddPriced(small.Store, Enumerable.Range(1, 3).ToArray());
        AddPriced(large.Store, Enumerable.Range(1, 900).ToArray());

        await small.Step.ExecuteAsync([.. Enumerable.Range(1, 3)], isFullRun: false, CancellationToken.None);
        await large.Step.ExecuteAsync([.. Enumerable.Range(1, 900)], isFullRun: false, CancellationToken.None);

        Assert.Equal(small.Store.StatementCount, large.Store.StatementCount);
        Assert.Equal(900, large.Store.Updated.Count);
    }

    [Fact]
    public async Task A_batch_larger_than_the_batch_size_is_split_into_chunks_of_that_size()
    {
        var harness = Harness.Create(batchSize: 10);
        harness.Store.LastFullRefresh = Now;
        AddPriced(harness.Store, Enumerable.Range(1, 25).ToArray());

        await harness.Step.ExecuteAsync([.. Enumerable.Range(1, 25)], isFullRun: false, CancellationToken.None);

        Assert.Equal(25, harness.Store.Updated.Count);
        Assert.Equal(3, harness.Store.HourlyCutoffs.Count);
    }

    private static void AddPriced(FakeReferencePriceChangeStore store, params int[] variants)
    {
        foreach (var variant in variants)
        {
            store.Current[variant] = new ReferencePriceCurrentRow(variant, 10m, 5, 2, 3m);
        }
    }

    private sealed class Harness
    {
        public required FakeReferencePriceChangeStore Store { get; init; }

        public required ReferencePriceChangeStep Step { get; init; }

        public static Harness Create(int batchSize = 1000, Dictionary<string, ReferencePriceChangeRuleOptions>? changeRules = null)
        {
            var changesOptions = new ReferencePriceChangesOptions { ChangeRefreshMinutes = 60 };
            foreach (var (gameSlug, rule) in changeRules ?? [])
            {
                changesOptions.ChangeRules.Add(gameSlug, rule);
            }

            var store = new FakeReferencePriceChangeStore { DailyReferenceToday = DateOnly.FromDateTime(Now) };
            var step = new ReferencePriceChangeStep(
                store,
                Options.Create(changesOptions),
                Options.Create(new ReferencePriceJobOptions { BatchSize = batchSize }),
                new PriceConfirmationRule(20m, 40m, 5, 1m),
                new FakeTimeProvider(Now),
                NullLogger<ReferencePriceChangeStep>.Instance);
            return new Harness { Store = store, Step = step };
        }
    }
}
