using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDailyCloseJob;

/// <summary>The close, quality gate, removal, rebalance and first constitution of <see cref="IndexDailyCloseCalculator"/> on fakes (ING-036).</summary>
public sealed class IndexDailyCloseCalculatorTests
{
    private static readonly DateOnly Day = CloseHarness.Day;
    private static readonly DateOnly NextDay = Day.AddDays(1);

    [Fact]
    public async Task The_close_is_the_hand_computed_value_and_passes_the_gate()
    {
        // (2 × 10 + 3 × 5 + 0.5 × 31) ÷ 0.047 = 50.5 ÷ 0.047 = 1074.468… → 1074.47; change against 1060 = 1.365… → 1.37 percent.
        var harness = ThreeConstituentHarness();
        harness.Store.DailyCloses[(1, Day.AddDays(-1))] = new StoredDailyClose(1060m, true);
        harness.Store.HourlyValues[1] = [1050m, 1080m, 1070m];

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Final, result.Kind);
        Assert.Equal(1074.47m, result.CloseValue);
        Assert.Equal(new IndexQualityGateResult(100m, 4, 1.37m, true), result.Gate);
        var write = Assert.Single(harness.Store.DailyWrites);
        Assert.Equal(new DailyCloseValue(1, new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc), 1074.47m, 1050m, 1080m, 1050m, 100m, 3, true), write);
        Assert.Equal(1074.47m, harness.Store.PreviousCloseValues[1]);
        Assert.Equal([new DateTime(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc)], harness.Store.MarketplaceQueries);
        var call = Assert.Single(harness.CacheWriter.Calls);
        Assert.Equal(["index:1"], call.Tags);
        Assert.True(call.PurgesEdge);
        Assert.Equal([Day], harness.DailyWriters.RolledUpDays);
        Assert.Equal("cs2-test Final 1074.47 change 1.37% gate passed (priced 100%, 4 marketplaces)", result.Describe());
    }

    [Fact]
    public async Task Without_hourly_values_open_high_and_low_are_the_close()
    {
        var harness = ThreeConstituentHarness();

        await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        var write = Assert.Single(harness.Store.DailyWrites);
        Assert.Equal((1074.47m, 1074.47m, 1074.47m), (write.OpenValue, write.HighValue, write.LowValue));
    }

    [Fact]
    public async Task A_nine_percent_move_fails_the_gate_and_the_close_is_provisional()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.DailyCloses[(1, Day.AddDays(-1))] = new StoredDailyClose(985.75m, true);

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Provisional, result.Kind);
        Assert.Equal(9.00m, result.Gate!.ChangePercent);
        Assert.False(result.Gate.Passed);
        Assert.False(Assert.Single(harness.Store.DailyWrites).IsFinal);
        Assert.Empty(harness.CacheWriter.Calls);
        Assert.False(harness.Store.PreviousCloseValues.ContainsKey(1));
    }

    [Fact]
    public async Task A_provisional_close_is_compared_with_the_previous_final_close_only()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.DailyCloses[(1, Day.AddDays(-2))] = new StoredDailyClose(1070m, true);
        harness.Store.DailyCloses[(1, Day.AddDays(-1))] = new StoredDailyClose(900m, false);

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Final, result.Kind);
        Assert.Equal(0.42m, result.Gate!.ChangePercent);
    }

    [Fact]
    public async Task Too_few_live_marketplaces_make_the_close_provisional()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.LiveMarketplaceCount = 2;

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Provisional, result.Kind);
        Assert.Equal(2, result.Gate!.LiveMarketplaceCount);
    }

    [Fact]
    public async Task Too_few_priced_constituents_make_the_close_provisional_but_it_is_still_stored()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m);
        harness.AddConstituent(1, 101, 2m, 0.5m, 10m);
        harness.AddConstituent(1, 102, 3m, 0.3m, 5m);
        harness.AddConstituent(1, 103, 0.5m, 0.2m, 31m, hasPrice: false);

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Provisional, result.Kind);
        Assert.Equal(1074.47m, result.CloseValue);
        Assert.Equal(66.67m, result.Gate!.PricedConstituentPercent);
        Assert.Equal(80m, Assert.Single(harness.Store.DailyWrites).CoveragePercent);
        Assert.Equal(IndexConstituentChangeKind.None, result.ConstituentChange);
    }

    [Fact]
    public async Task A_final_close_survives_a_rerun_with_different_prices()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.DailyCloses[(1, Day)] = new StoredDailyClose(1000m, true);

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.AlreadyFinal, result.Kind);
        Assert.Equal(1000m, result.CloseValue);
        Assert.Null(result.Gate);
        Assert.Empty(harness.Store.DailyWrites);
        Assert.Equal(new StoredDailyClose(1000m, true), harness.Store.DailyCloses[(1, Day)]);
        Assert.Empty(harness.CacheWriter.Calls);
    }

    [Fact]
    public async Task A_provisional_close_is_replaced_by_a_rerun()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.DailyCloses[(1, Day)] = new StoredDailyClose(1000m, false);

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.Final, result.Kind);
        Assert.Equal(new StoredDailyClose(1074.47m, true), harness.Store.DailyCloses[(1, Day)]);
    }

    [Fact]
    public async Task A_constituent_without_a_price_for_eight_days_is_removed_and_the_close_keeps_its_value()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m);
        harness.AddConstituent(1, 101, 2m, 0.5m, 10m);
        harness.AddConstituent(1, 102, 3m, 0.3m, 5m);
        harness.AddConstituent(1, 103, 0.5m, 0.2m, 31m, hasPrice: false, lostAtUtc: new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc));

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(1074.47m, result.CloseValue);
        Assert.Equal(IndexConstituentChangeKind.Removed, result.ConstituentChange);
        Assert.Equal(1, result.RemovedCount);
        Assert.Equal(Day, harness.Store.Constituents.Single(row => row.VariantIdentifier == 103).EffectiveToDate);
        Assert.Equal([101, 102], harness.Store.Current(1).Select(row => row.VariantIdentifier).Order());
        Assert.Equal(1m, harness.Store.Current(1).Sum(row => row.Weight));
        Assert.Equal(1074.47m, Math.Round(harness.Store.CurrentValue(1), 2, MidpointRounding.AwayFromZero));
        Assert.Contains(harness.CacheWriter.Calls, call => call.PurgesEdge && call.Tags.Contains("index:1"));
    }

    [Fact]
    public async Task A_constituent_without_a_price_for_seven_days_is_kept()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m);
        harness.AddConstituent(1, 101, 2m, 0.5m, 10m);
        harness.AddConstituent(1, 102, 3m, 0.3m, 5m);
        harness.AddConstituent(1, 103, 0.5m, 0.2m, 31m, hasPrice: false, lostAtUtc: new DateTime(2026, 12, 24, 23, 0, 0, DateTimeKind.Utc));

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexConstituentChangeKind.None, result.ConstituentChange);
        Assert.Equal(3, harness.Store.Current(1).Count());
        Assert.Equal(0.047m, harness.Store.Indexes[1].Divisor);
    }

    [Fact]
    public async Task A_rerun_after_a_removal_keeps_the_close_and_removes_nothing_more()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m);
        harness.AddConstituent(1, 101, 2m, 0.5m, 10m);
        harness.AddConstituent(1, 102, 3m, 0.3m, 5m);
        harness.AddConstituent(1, 103, 0.5m, 0.2m, 31m, hasPrice: false, lostAtUtc: new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc));
        var calculator = harness.Create();
        await calculator.CloseDayAsync(1, Day, CancellationToken.None);

        var writes = harness.Store.DailyWrites.Count;

        var rerun = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        // The remaining constituents are all priced, but the close of the day stays the provisional one it was.
        Assert.Equal(IndexCloseKind.ProvisionalKept, rerun.Kind);
        Assert.Equal(1074.47m, rerun.CloseValue);
        Assert.Equal(IndexConstituentChangeKind.None, rerun.ConstituentChange);
        Assert.Equal(writes, harness.Store.DailyWrites.Count);
        Assert.Equal(new StoredDailyClose(1074.47m, false), harness.Store.DailyCloses[(1, Day)]);
        Assert.Equal(3, harness.Store.Constituents.Count);
    }

    [Fact]
    public async Task On_the_rebalance_day_the_new_constituents_keep_the_close_to_two_decimals()
    {
        var harness = ThreeConstituentHarness();
        var rule = AddRebalanceDefinition(harness, "cs2-test", "CapitalisationWeightedCapped", maximumWeightPercent: "50");

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexConstituentChangeKind.Rebalanced, result.ConstituentChange);
        Assert.Equal([((short)1, Day)], rule.Calls);
        Assert.All(harness.Store.Constituents.Where(row => row.EffectiveFromDate < NextDay), row => Assert.Equal(Day, row.EffectiveToDate));
        var current = harness.Store.Current(1).OrderBy(row => row.Position).ToList();
        Assert.All(current, row => Assert.Equal(NextDay, row.EffectiveFromDate));
        Assert.Equal([201, 202, 203], current.Select(row => row.VariantIdentifier));
        // Capitalisation 6 : 3 : 1 capped at 50 percent: 0.5, then 0.5 shared 3 : 1.
        Assert.Equal([0.5m, 0.375m, 0.125m], current.Select(row => row.Weight));
        Assert.Equal(result.CloseValue, Math.Round(harness.Store.CurrentValue(1), 2, MidpointRounding.AwayFromZero));
        Assert.Equal("Live", harness.Store.Indexes[1].Status);
    }

    [Fact]
    public async Task A_rerun_of_the_rebalance_inserts_nothing()
    {
        var harness = ThreeConstituentHarness();
        var rule = AddRebalanceDefinition(harness, "cs2-test", "Equal");
        await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);
        var rowCount = harness.Store.Constituents.Count;
        var divisor = harness.Store.Indexes[1].Divisor;

        var rerun = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.AlreadyFinal, rerun.Kind);
        Assert.Equal(IndexConstituentChangeKind.None, rerun.ConstituentChange);
        Assert.Equal(1074.47m, rerun.CloseValue);
        Assert.Equal(rowCount, harness.Store.Constituents.Count);
        Assert.Equal(divisor, harness.Store.Indexes[1].Divisor);
        Assert.Single(rule.Calls);
    }

    [Fact]
    public async Task No_rebalance_happens_when_the_next_day_is_not_the_rebalance_day()
    {
        var harness = ThreeConstituentHarness();
        var rule = AddRebalanceDefinition(harness, "cs2-test", "Equal", rebalanceDayOfMonth: "15");

        var result = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);

        Assert.Equal(IndexConstituentChangeKind.None, result.ConstituentChange);
        Assert.Empty(rule.Calls);
        Assert.Equal(3, harness.Store.Constituents.Count);
    }

    [Fact]
    public async Task A_rebalance_without_a_registered_selection_rule_throws_after_the_close_is_stored()
    {
        var harness = ThreeConstituentHarness();
        AddRebalanceDefinition(harness, "cs2-test", "Equal");
        harness.SelectionRules.Clear();

        await Assert.ThrowsAsync<IndexDailyCloseException>(() => harness.Create().CloseDayAsync(1, Day, CancellationToken.None));

        Assert.Single(harness.Store.DailyWrites);
        Assert.Equal(3, harness.Store.Constituents.Count);
    }

    [Fact]
    public async Task A_capped_weighting_without_its_cap_throws()
    {
        var harness = ThreeConstituentHarness();
        AddRebalanceDefinition(harness, "cs2-test", "CapitalisationWeightedCapped");

        await Assert.ThrowsAsync<IndexDailyCloseException>(() => harness.Create().CloseDayAsync(1, Day, CancellationToken.None));
    }

    [Fact]
    public async Task A_draft_index_is_constituted_at_exactly_its_base_value_and_becomes_live()
    {
        var harness = new CloseHarness();
        harness.AddIndex(5, "cs2-draft", 1m, status: "Draft", baseDate: NextDay);
        var rule = AddRebalanceDefinition(harness, "cs2-draft", "Equal");

        var result = await harness.Create().CloseDayAsync(5, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.NoClose, result.Kind);
        Assert.Equal(IndexConstituentChangeKind.FirstConstitution, result.ConstituentChange);
        Assert.Equal([((short)5, Day)], rule.Calls);
        Assert.Equal("Live", harness.Store.Indexes[5].Status);
        Assert.Equal(1000.00m, Math.Round(harness.Store.CurrentValue(5), 2, MidpointRounding.AwayFromZero));
        Assert.All(harness.Store.Current(5), row => Assert.Equal(NextDay, row.EffectiveFromDate));
        Assert.Empty(harness.Store.DailyWrites);
    }

    [Fact]
    public async Task A_draft_index_is_not_constituted_before_its_base_date()
    {
        var harness = new CloseHarness();
        harness.AddIndex(5, "cs2-draft", 1m, status: "Draft", baseDate: NextDay.AddDays(1));
        var rule = AddRebalanceDefinition(harness, "cs2-draft", "Equal");

        var result = await harness.Create().CloseDayAsync(5, Day, CancellationToken.None);

        Assert.Equal(IndexConstituentChangeKind.None, result.ConstituentChange);
        Assert.Empty(rule.Calls);
        Assert.Equal("Draft", harness.Store.Indexes[5].Status);
    }

    [Fact]
    public async Task A_direct_value_index_closes_with_the_provider_value_at_midnight()
    {
        var harness = new CloseHarness();
        harness.AddIndex(3, "cs2-cap", 1m);
        harness.Set("Indexes:Definitions:cs2-cap:Weighting", "DirectValue");
        harness.Set("Indexes:Definitions:cs2-cap:SelectionRule", "Capitalisation");
        var provider = new FakeCloseValueProvider("Capitalisation", 1234567.891m);
        harness.Providers.Add(provider);

        var result = await harness.Create().CloseDayAsync(3, Day, CancellationToken.None);

        Assert.Equal([((short)3, new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc))], provider.Calls);
        Assert.Equal(IndexCloseKind.Final, result.Kind);
        Assert.Equal(1234567.89m, result.CloseValue);
        var write = Assert.Single(harness.Store.DailyWrites);
        Assert.Equal((100m, (short)0), (write.CoveragePercent, write.ConstituentCount));
        Assert.Empty(harness.DailyWriters.RolledUpDays);
    }

    [Fact]
    public async Task A_direct_value_index_without_a_value_throws()
    {
        var harness = new CloseHarness();
        harness.AddIndex(3, "cs2-cap", 1m);
        harness.Set("Indexes:Definitions:cs2-cap:Weighting", "DirectValue");
        harness.Set("Indexes:Definitions:cs2-cap:SelectionRule", "Capitalisation");
        harness.Providers.Add(new FakeCloseValueProvider("Capitalisation", null));

        await Assert.ThrowsAsync<IndexDailyCloseException>(() => harness.Create().CloseDayAsync(3, Day, CancellationToken.None));
        Assert.Empty(harness.Store.DailyWrites);
    }

    [Fact]
    public async Task A_constituent_without_a_daily_close_throws_and_writes_nothing()
    {
        var harness = ThreeConstituentHarness();
        harness.Store.ClosePrices.Remove(103);

        await Assert.ThrowsAsync<IndexDailyCloseException>(() => harness.Create().CloseDayAsync(1, Day, CancellationToken.None));
        Assert.Empty(harness.Store.DailyWrites);
    }

    [Fact]
    public async Task A_day_before_the_base_date_and_a_retired_index_get_no_close()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m, baseDate: NextDay);
        harness.AddConstituent(1, 101, 2m, 1m, 10m);
        harness.AddIndex(2, "cs2-retired", 1m, status: "Retired");

        var early = await harness.Create().CloseDayAsync(1, Day, CancellationToken.None);
        var retired = await harness.Create().CloseDayAsync(2, Day, CancellationToken.None);

        Assert.Equal(IndexCloseKind.NoClose, early.Kind);
        Assert.Equal(IndexCloseKind.NoClose, retired.Kind);
        Assert.Empty(harness.Store.DailyWrites);
    }

    [Fact]
    public async Task The_daily_rows_of_a_day_are_recomputed_once_per_calculator()
    {
        var harness = ThreeConstituentHarness();
        harness.AddIndex(2, "cs2-second", 0.05m);
        harness.AddConstituent(2, 104, 1m, 1m, 50m);
        var calculator = harness.Create();

        await calculator.CloseDayAsync(1, Day, CancellationToken.None);
        await calculator.CloseDayAsync(2, Day, CancellationToken.None);

        Assert.Equal([Day], harness.DailyWriters.RolledUpDays);
    }

    [Fact]
    public async Task An_unknown_index_throws()
    {
        await Assert.ThrowsAsync<IndexDailyCloseException>(() => new CloseHarness().Create().CloseDayAsync(9, Day, CancellationToken.None));
    }

    [Fact]
    public void The_price_state_comes_from_the_newest_hourly_row_then_from_the_reference_price()
    {
        var priced = Row(lastHourly: new DateTime(2026, 12, 31, 3, 0, 0, DateTimeKind.Utc), lastHourlyHasPrice: true);
        var lost = Row(lastHourly: new DateTime(2026, 12, 28, 23, 0, 0, DateTimeKind.Utc), lastHourlyHasPrice: false);
        var lostByReference = Row(hasReferenceRow: true, changedAt: new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc));
        var pricedByReference = Row(hasReferenceRow: true, hasCurrentPrice: true, changedAt: new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc));
        var changedLater = Row(hasReferenceRow: true, changedAt: new DateTime(2027, 1, 1, 5, 0, 0, DateTimeKind.Utc));

        Assert.Equal((true, 0), IndexDailyCloseCalculator.PriceStateAtClose(priced, Day));
        Assert.Equal((false, 3), IndexDailyCloseCalculator.PriceStateAtClose(lost, Day));
        Assert.Equal((false, 10), IndexDailyCloseCalculator.PriceStateAtClose(lostByReference, Day));
        Assert.Equal((true, 0), IndexDailyCloseCalculator.PriceStateAtClose(pricedByReference, Day));
        Assert.Equal((false, 0), IndexDailyCloseCalculator.PriceStateAtClose(changedLater, Day));
        Assert.Equal((false, 0), IndexDailyCloseCalculator.PriceStateAtClose(Row(), Day));
    }

    [Fact]
    public void A_constituent_without_a_close_is_never_fresh()
    {
        var row = new ConstituentCloseRow(101, 1m, 1m, 1, null, new DateTime(2026, 12, 31, 3, 0, 0, DateTimeKind.Utc), true, true, true, null);

        var price = IndexDailyCloseCalculator.ToConstituentPrice(row, Day);

        Assert.False(price.IsFresh);
        Assert.Null(price.Price);
    }

    private static ConstituentCloseRow Row(
        DateTime? lastHourly = null,
        bool lastHourlyHasPrice = false,
        bool hasReferenceRow = false,
        bool hasCurrentPrice = false,
        DateTime? changedAt = null) =>
        new(101, 1m, 1m, 1, 10m, lastHourly, lastHourlyHasPrice, hasReferenceRow, hasCurrentPrice, changedAt);

    private static CloseHarness ThreeConstituentHarness()
    {
        var harness = new CloseHarness();
        harness.AddIndex(1, "cs2-test", 0.047m);
        harness.AddConstituent(1, 101, 2m, 0.5m, 10m);
        harness.AddConstituent(1, 102, 3m, 0.3m, 5m);
        harness.AddConstituent(1, 103, 0.5m, 0.2m, 31m);
        return harness;
    }

    private static FakeSelectionRule AddRebalanceDefinition(
        CloseHarness harness,
        string slug,
        string weighting,
        string? maximumWeightPercent = null,
        string rebalanceDayOfMonth = "1")
    {
        harness.Set($"Indexes:Definitions:{slug}:Name", "Test");
        harness.Set($"Indexes:Definitions:{slug}:SelectionRule", "FakeRule");
        harness.Set($"Indexes:Definitions:{slug}:Weighting", weighting);
        harness.Set($"Indexes:Definitions:{slug}:RebalanceDayOfMonth", rebalanceDayOfMonth);
        harness.Set($"Indexes:Definitions:{slug}:Rule:MaximumWeightPercent", maximumWeightPercent);
        harness.Store.ClosePrices[201] = 40m;
        harness.Store.ClosePrices[202] = 12.5m;
        harness.Store.ClosePrices[203] = 7m;
        var rule = new FakeSelectionRule("FakeRule", [new IndexCandidate(201, 6m), new IndexCandidate(202, 3m), new IndexCandidate(203, 1m)]);
        harness.SelectionRules.Add(rule);
        return rule;
    }
}
