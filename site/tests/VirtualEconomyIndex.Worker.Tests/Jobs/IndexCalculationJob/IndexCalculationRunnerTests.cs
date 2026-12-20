using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexCalculationJob;

/// <summary>The price, coverage, publication and invalidation rules of <see cref="IndexCalculationRunner"/> on a fake store (ING-035).</summary>
public sealed class IndexCalculationRunnerTests
{
    private static readonly DateTime AsOf = new(2027, 1, 1, 12, 34, 56, 789, DateTimeKind.Utc);
    private static readonly DateTime HourStart = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public async Task A_three_constituent_index_gets_the_hand_computed_value()
    {
        // (2 × 10 + 3 × 5 + 0.5 × 31) ÷ 0.047 = 50.5 ÷ 0.047 = 1074.468085… → 1074.47.
        var harness = new Harness();
        harness.AddIndex(1, "three", 0.047m, Fresh(101, 2m, 0.5m, 10m), Fresh(102, 3m, 0.3m, 5m), Fresh(103, 0.5m, 0.2m, 31m));

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        var write = Assert.Single(harness.Store.Writes);
        Assert.Equal(new HourlyIndexValue(1, HourStart, 1074.47m, 100m, 3, new DateTime(2027, 1, 1, 12, 34, 56, DateTimeKind.Utc)), write);
        Assert.Equal(DateTimeKind.Utc, write.PeriodStartUtc.Kind);
        var outcome = Assert.Single(summary.Outcomes);
        Assert.Equal(IndexCalculationOutcomeKind.Published, outcome.Kind);
        Assert.Equal(1074.47m, outcome.Value);
        Assert.Equal([Today], harness.Store.AsOfDates);
    }

    [Fact]
    public async Task The_value_is_rounded_to_two_decimals_half_away_from_zero()
    {
        var harness = new Harness();
        harness.AddIndex(1, "midpoint", 1m, Fresh(101, 1m, 1m, 1000.005m));
        harness.AddIndex(2, "down", 1m, Fresh(102, 1m, 1m, 1000.0049m));

        await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Equal([1000.01m, 1000.00m], harness.Store.Writes.Select(write => write.Value));
    }

    [Fact]
    public async Task The_number_of_decimals_comes_from_configuration()
    {
        var harness = new Harness(decimalPlaces: 3);
        harness.AddIndex(1, "three-decimals", 1m, Fresh(101, 1m, 1m, 1000.0049m));

        await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Equal(1000.005m, Assert.Single(harness.Store.Writes).Value);
    }

    [Fact]
    public async Task A_constituent_without_a_reference_price_carries_its_three_day_old_close()
    {
        // (1 × 100 + 1 × 50) ÷ 0.15 = 1000; coverage is the weight of the fresh constituent only.
        var harness = new Harness();
        harness.AddIndex(1, "carried", 0.15m, Fresh(101, 1m, 0.95m, 100m), Closed(102, 1m, 0.05m, 50m, Today.AddDays(-3)));

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        var write = Assert.Single(harness.Store.Writes);
        Assert.Equal(1000m, write.Value);
        Assert.Equal(95m, write.CoveragePercent);
        Assert.Equal(2, write.ConstituentCount);
        Assert.Equal(IndexCalculationOutcomeKind.Published, Assert.Single(summary.Outcomes).Kind);
    }

    [Fact]
    public async Task A_close_exactly_the_maximum_carry_forward_days_old_is_carried_and_one_a_day_older_is_not()
    {
        var harness = new Harness();
        harness.AddIndex(1, "seven", 0.15m, Fresh(101, 1m, 0.95m, 100m), Closed(102, 1m, 0.05m, 50m, Today.AddDays(-7)));
        harness.AddIndex(2, "eight", 0.15m, Fresh(103, 1m, 0.95m, 100m), Closed(104, 1m, 0.05m, 50m, Today.AddDays(-8)));

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Equal([1], harness.Store.Writes.Select(write => (int)write.IndexIdentifier));
        Assert.Equal(IndexCalculationOutcomeKind.MissingPrice, summary.Outcomes[1].Kind);
        Assert.Equal(95m, summary.Outcomes[1].CoveragePercent);
        Assert.Equal(1, summary.NotPublishedCount);
    }

    [Fact]
    public async Task A_constituent_that_never_had_a_price_stops_the_value()
    {
        var harness = new Harness();
        harness.AddIndex(1, "unpriced", 1m, Fresh(101, 1m, 0.99m, 100m), new ConstituentPriceRow(102, 1m, 0.01m, null, null, null));

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(harness.Store.Writes);
        Assert.Equal(IndexCalculationOutcomeKind.MissingPrice, Assert.Single(summary.Outcomes).Kind);
    }

    [Fact]
    public async Task Coverage_of_85_percent_writes_nothing_and_publishes_no_tag()
    {
        var harness = new Harness();
        harness.AddIndex(1, "thin", 1m, Fresh(101, 1m, 0.85m, 100m), Closed(102, 1m, 0.15m, 50m, Today.AddDays(-1)));

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(harness.Store.Writes);
        Assert.Empty(harness.CacheWriter.Calls);
        var outcome = Assert.Single(summary.Outcomes);
        Assert.Equal(IndexCalculationOutcomeKind.CoverageTooLow, outcome.Kind);
        Assert.Equal(85m, outcome.CoveragePercent);
        Assert.Null(outcome.Value);
    }

    [Fact]
    public async Task Coverage_of_exactly_90_percent_is_published()
    {
        var harness = new Harness();
        harness.AddIndex(1, "edge", 1m, Fresh(101, 1m, 0.9m, 100m), Closed(102, 1m, 0.1m, 50m, Today.AddDays(-1)));

        await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Equal(90m, Assert.Single(harness.Store.Writes).CoveragePercent);
    }

    [Fact]
    public async Task An_index_without_constituents_and_without_a_provider_is_skipped()
    {
        var harness = new Harness();
        harness.AddIndex(1, "empty", 1m);

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(harness.Store.Writes);
        Assert.Equal(IndexCalculationOutcomeKind.Skipped, Assert.Single(summary.Outcomes).Kind);
        Assert.Equal(1, summary.SkippedCount);
    }

    [Fact]
    public async Task A_direct_value_index_takes_the_rounded_value_of_its_provider_with_coverage_100()
    {
        var provider = new FakeDirectValueProvider("FakeCapitalisation", 123456789.125m);
        var harness = new Harness(
            new Dictionary<string, string?>
            {
                ["Indexes:Definitions:fake-capitalisation:Name"] = "Fake capitalisation",
                ["Indexes:Definitions:fake-capitalisation:SelectionRule"] = "FakeCapitalisation",
                ["Indexes:Definitions:fake-capitalisation:Weighting"] = "DirectValue",
            },
            providers: [new FakeDirectValueProvider("Other", 1m), provider]);
        harness.AddIndex(3, "fake-capitalisation", 1m);

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Equal([(3, AsOf)], provider.Calls.Select(call => ((int)call.IndexIdentifier, call.AsOfUtc)));
        Assert.Equal(new HourlyIndexValue(3, HourStart, 123456789.13m, 100m, 0, new DateTime(2027, 1, 1, 12, 34, 56, DateTimeKind.Utc)), Assert.Single(harness.Store.Writes));
        Assert.Empty(harness.Store.AsOfDates);
        Assert.Equal(IndexCalculationOutcomeKind.Published, Assert.Single(summary.Outcomes).Kind);
    }

    [Fact]
    public async Task A_direct_value_index_whose_provider_has_no_value_writes_nothing()
    {
        var harness = new Harness(DirectValueDefinition("fake-capitalisation", "FakeCapitalisation"), providers: [new FakeDirectValueProvider("FakeCapitalisation", null)]);
        harness.AddIndex(3, "fake-capitalisation", 1m);

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(harness.Store.Writes);
        Assert.Equal(IndexCalculationOutcomeKind.NoDirectValue, Assert.Single(summary.Outcomes).Kind);
    }

    [Fact]
    public async Task A_direct_value_index_without_a_registered_provider_is_skipped()
    {
        var harness = new Harness(DirectValueDefinition("fake-capitalisation", "Missing"), providers: [new FakeDirectValueProvider("FakeCapitalisation", 5m)]);
        harness.AddIndex(3, "fake-capitalisation", 1m);

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(harness.Store.Writes);
        Assert.Equal(IndexCalculationOutcomeKind.Skipped, Assert.Single(summary.Outcomes).Kind);
    }

    [Fact]
    public async Task A_changed_value_writes_the_index_tags_once_without_an_edge_purge()
    {
        var harness = new Harness();
        harness.AddIndex(1, "first", 1m, Fresh(101, 1m, 1m, 10m));
        harness.AddIndex(2, "second", 1m, Fresh(102, 1m, 1m, 20m));

        await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        var call = Assert.Single(harness.CacheWriter.Calls);
        Assert.Equal(["index:1", "index:2"], call.Tags);
        Assert.False(call.PurgesEdge);
    }

    [Fact]
    public async Task An_unchanged_value_writes_no_tag()
    {
        var harness = new Harness();
        harness.Store.WriteChangesRows = false;
        harness.AddIndex(1, "first", 1m, Fresh(101, 1m, 1m, 10m));

        await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Single(harness.Store.Writes);
        Assert.Empty(harness.CacheWriter.Calls);
    }

    [Fact]
    public async Task No_live_index_writes_nothing()
    {
        var harness = new Harness();

        var summary = await harness.Runner.CalculateAsync(AsOf, CancellationToken.None);

        Assert.Empty(summary.Outcomes);
        Assert.Empty(harness.CacheWriter.Calls);
        Assert.Contains("0 published, 0 not published, 0 skipped", summary.Describe(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_reference_price_is_fresh_and_a_close_is_carried_with_its_age()
    {
        Assert.Equal(new Domain.Indexes.ConstituentPrice(1, 2m, 0.5m, 10m, true, 0), IndexCalculationRunner.ToConstituentPrice(Fresh(1, 2m, 0.5m, 10m) with { LatestClosePrice = 9m, LatestCloseDate = Today.AddDays(-1) }, Today, 7));
        Assert.Equal(new Domain.Indexes.ConstituentPrice(1, 2m, 0.5m, 9m, false, 3), IndexCalculationRunner.ToConstituentPrice(Closed(1, 2m, 0.5m, 9m, Today.AddDays(-3)), Today, 7));
        Assert.Equal(new Domain.Indexes.ConstituentPrice(1, 2m, 0.5m, null, false, 9), IndexCalculationRunner.ToConstituentPrice(Closed(1, 2m, 0.5m, 9m, Today.AddDays(-9)), Today, 7));
        Assert.Equal(new Domain.Indexes.ConstituentPrice(1, 2m, 0.5m, null, false, 8), IndexCalculationRunner.ToConstituentPrice(new ConstituentPriceRow(1, 2m, 0.5m, null, null, null), Today, 7));
    }

    private static ConstituentPriceRow Fresh(int variant, decimal units, decimal weight, decimal price) =>
        new(variant, units, weight, price, null, null);

    private static ConstituentPriceRow Closed(int variant, decimal units, decimal weight, decimal close, DateOnly closeDate) =>
        new(variant, units, weight, null, close, closeDate);

    private static Dictionary<string, string?> DirectValueDefinition(string slug, string selectionRule) => new()
    {
        [$"Indexes:Definitions:{slug}:Name"] = slug,
        [$"Indexes:Definitions:{slug}:SelectionRule"] = selectionRule,
        [$"Indexes:Definitions:{slug}:Weighting"] = "DirectValue",
    };

    private sealed class Harness
    {
        public Harness(Dictionary<string, string?>? configurationValues = null, IReadOnlyList<IIndexDirectValueProvider>? providers = null, int decimalPlaces = 2)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(configurationValues ?? []).Build();
            Runner = new IndexCalculationRunner(
                Store,
                providers ?? [],
                CacheWriter,
                configuration,
                Options.Create(new IndexCalculationJobOptions { DecimalPlaces = decimalPlaces }),
                NullLogger<IndexCalculationRunner>.Instance);
        }

        public FakeIndexCalculationStore Store { get; } = new();

        public RecordingIndexCacheWriter CacheWriter { get; } = new();

        public IndexCalculationRunner Runner { get; }

        public void AddIndex(short identifier, string slug, decimal divisor, params ConstituentPriceRow[] constituents)
        {
            Store.Indexes.Add(new LiveIndexRow(identifier, slug, slug, divisor));
            Store.Constituents[identifier] = [.. constituents];
        }
    }
}
