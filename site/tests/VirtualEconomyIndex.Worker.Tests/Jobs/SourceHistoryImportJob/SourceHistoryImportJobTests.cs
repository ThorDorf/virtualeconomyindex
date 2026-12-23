using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob.SourceHistoryImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SourceHistoryImportJob;

/// <summary><c>SourceHistoryImportJob</c> with stub clients and an in-memory store: no request, no database.</summary>
public sealed class SourceHistoryImportJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(Now));
    private readonly StubStore store = new();
    private readonly StubWriter writer = new();

    [Fact]
    public async Task Cohort_variants_are_imported_before_all_others()
    {
        // Variant 1 has the largest capitalisation; 2 and 3 are on pages of the next cohort, 4 on a page of the open one.
        store.AddVariants(1, 2, 3, 4);
        store.Pages = new CohortPages("open:1;next:2", [new("Variant", 2, 900, false), new("Item", 30, 500, false), new("Variant", 4, 100, true)]);
        var client = new StubClient("Fast");

        await RunToEndAsync(client);

        Assert.Equal(["Name 4", "Name 2", "Name 3", "Name 1"], client.RequestedNames);
        Assert.All(client.RequestedGames, game => Assert.Equal("730", game));
    }

    [Fact]
    public async Task Other_variants_follow_the_market_capitalisation_and_a_default_variant_comes_first_in_a_cohort()
    {
        store.Variants.Add(new ImportVariant(1, 10, "Name 1", false, null, 5m));
        store.Variants.Add(new ImportVariant(2, 10, "Name 2", true, null, 1m));
        store.Variants.Add(new ImportVariant(3, 11, "Name 3", true, null, 7m));
        store.Variants.Add(new ImportVariant(4, 12, "Name 4", true, null, 9m));
        store.Pages = new CohortPages("open:1;next:", [new("Item", 10, 100, true)]);
        var client = new StubClient("Fast");

        await RunToEndAsync(client);

        Assert.Equal(["Name 2", "Name 1", "Name 4", "Name 3"], client.RequestedNames);
    }

    [Fact]
    public async Task Default_variants_that_enough_marketplaces_list_come_first_by_the_value_traded()
    {
        store.Variants.Add(new ImportVariant(1, 10, "Largest capitalisation", true, null, 900m, PricedMarketplaceCount: 2, TradedValue: 900m));
        store.Variants.Add(new ImportVariant(2, 11, "Little traded", true, null, 800m, PricedMarketplaceCount: 3, TradedValue: 1m));
        store.Variants.Add(new ImportVariant(3, 12, "Much traded", true, null, 1m, PricedMarketplaceCount: 3, TradedValue: 50m));
        store.Variants.Add(new ImportVariant(4, 12, "Not the default", false, null, 2m, PricedMarketplaceCount: 4, TradedValue: 70m));
        var client = new StubClient("Fast");

        await RunToEndAsync(client);

        Assert.Equal(["Much traded", "Little traded", "Largest capitalisation", "Not the default"], client.RequestedNames);
    }

    [Fact]
    public async Task A_default_variant_and_an_index_constituent_keep_more_days_than_the_other_variants()
    {
        store.Variants.Add(new ImportVariant(1, 10, "Name 1", true, null, 5m));
        store.Variants.Add(new ImportVariant(2, 10, "Name 2", false, null, 1m));
        store.Variants.Add(new ImportVariant(3, 10, "Name 3", false, null, 1m, IsIndexConstituent: true));
        var today = DateOnly.FromDateTime(Now);
        var client = new StubClient("Fast") { Days = [today.AddDays(-366), today.AddDays(-365), today.AddDays(-91), today.AddDays(-90)] };

        await RunToEndAsync(client);

        Assert.Equal([today.AddDays(-365), today.AddDays(-91), today.AddDays(-90)], writer.Daily.Where(row => row.VariantIdentifier == 1).Select(row => row.PriceDate));
        Assert.Equal(3, writer.Daily.Count(row => row.VariantIdentifier == 3));
        Assert.Equal([today.AddDays(-90)], writer.Daily.Where(row => row.VariantIdentifier == 2).Select(row => row.PriceDate));
    }

    [Fact]
    public async Task Related_series_in_an_answer_are_stored_without_a_request_of_their_own()
    {
        store.AddVariants(1, 2, 3);
        var client = new StubClient("Fast");
        client.RelatedNames["Name 1"] = ["Name 3", "Not in the catalogue"];

        await RunToEndAsync(client);

        Assert.Equal(["Name 1", "Name 2"], client.RequestedNames);
        Assert.Equal([1, 2, 3], writer.Daily.Select(row => row.VariantIdentifier).Order());
    }

    [Fact]
    public async Task A_paused_source_does_not_stop_another_source()
    {
        store.AddVariants(1, 2, 3);
        var paused = new StubClient("Paused") { Failure = _ => new ConnectorPausedException("Paused", Now.AddMinutes(10), 429) };
        var working = new StubClient("Working");

        var results = await RunToEndAsync(paused, working);

        Assert.Single(paused.RequestedNames);
        Assert.Equal(3, working.RequestedNames.Count);
        Assert.Equal(3, writer.Daily.Count);
        Assert.Equal(1, results.Sum(result => result.FailedCount));
    }

    [Fact]
    public async Task A_paused_source_goes_on_after_the_skipped_variant_when_its_pause_has_ended()
    {
        store.AddVariants(1, 2, 3);
        var client = new StubClient("Slow") { Failure = name => name == "Name 1" ? new ConnectorPausedException("Slow", Now.AddMinutes(4), 429) : null };
        await RunToEndAsync(client);
        clock.Advance(TimeSpan.FromMinutes(5));

        await RunToEndAsync(client);

        Assert.Equal(["Name 1", "Name 2", "Name 3"], client.RequestedNames);
    }

    [Fact]
    public async Task A_404_skips_the_variant()
    {
        store.AddVariants(1, 2);
        var missing = new StubClient("Fast") { Failure = name => name == "Name 1" ? new HttpRequestException("missing", null, HttpStatusCode.NotFound) : null };
        await RunToEndAsync(missing);
        Assert.Equal(["Name 1", "Name 2"], missing.RequestedNames);
        Assert.Equal(2, Assert.Single(writer.Daily).VariantIdentifier);
    }

    [Fact]
    public async Task An_unusable_answer_skips_the_variant_and_a_source_rests_after_three_in_a_row()
    {
        store.AddVariants(1, 2, 3, 4, 5, 6);
        var broken = new StubClient("Broken")
        {
            Failure = name => name switch
            {
                "Name 1" => new System.Text.Json.JsonException("not JSON"),
                "Name 2" => null,
                "Name 3" => new Polly.CircuitBreaker.BrokenCircuitException(),
                _ => new HttpRequestException("broken", null, HttpStatusCode.InternalServerError),
            },
        };
        var working = new StubClient("Working");

        await RunToEndAsync(broken, working);

        Assert.Equal(["Name 1", "Name 2", "Name 3", "Name 4", "Name 5"], broken.RequestedNames);
        Assert.Equal(6, working.RequestedNames.Count);

        // After the rest the walk returns to the first of the three once, then passes them.
        clock.Advance(TimeSpan.FromMinutes(61));
        await RunToEndAsync(broken, working);
        Assert.Equal(["Name 3", "Name 4", "Name 5"], broken.RequestedNames.Skip(5));
        clock.Advance(TimeSpan.FromMinutes(61));
        await RunToEndAsync(broken, working);
        Assert.Equal(["Name 6"], broken.RequestedNames.Skip(8));
        Assert.Equal(6, working.RequestedNames.Count);
    }

    [Fact]
    public async Task A_second_run_within_the_refresh_days_makes_no_request()
    {
        // Variant 2 has no series at the source, so no stored row says that it was asked for.
        store.AddVariants(1, 2);
        var client = new StubClient("Fast") { EmptyNames = { "Name 2" }, Statistics = [Statistic("Name 1", 30)] };
        await RunToEndAsync(client);
        clock.Advance(TimeSpan.FromMinutes(5));

        var second = await RunToEndAsync(client);

        Assert.Equal(["Name 1", "Name 2"], client.RequestedNames);
        Assert.Equal(1, client.StatisticsRequestCount);
        Assert.Equal(0, Assert.Single(second).ProcessedCount);

        clock.Advance(TimeSpan.FromDays(8));
        await RunToEndAsync(client);
        Assert.Equal(4, client.RequestedNames.Count);
        Assert.Equal(2, client.StatisticsRequestCount);
    }

    [Fact]
    public async Task A_series_imported_recently_is_not_requested_when_a_cohort_change_restarts_the_walk()
    {
        store.AddVariants(1, 2);
        var client = new StubClient("Fast");
        await RunToEndAsync(client);
        store.AddVariants(3);
        store.Fresh.UnionWith([("Fast", 1), ("Fast", 2)]);
        store.Pages = new CohortPages("open:2;next:3", []);

        await RunToEndAsync(client);

        Assert.Equal(["Name 1", "Name 2", "Name 3"], client.RequestedNames);
    }

    [Fact]
    public async Task A_slow_source_does_not_hold_back_a_fast_one()
    {
        store.AddVariants([.. Enumerable.Range(1, 20)]);
        var slow = new StubClient("Slow") { OnRequest = () => clock.Advance(TimeSpan.FromSeconds(1)) };
        var fast = new StubClient("Fast") { OnRequest = () => clock.Advance(TimeSpan.FromSeconds(1)) };

        var result = await RunStepAsync(null, 20, slow, fast);

        // Slow allows one request per 12 seconds, Fast one per second.
        Assert.False(result.IsComplete);
        Assert.Equal(2, slow.RequestedNames.Count);
        Assert.Equal(18, fast.RequestedNames.Count);
    }

    [Fact]
    public async Task The_saved_position_continues_each_source_and_a_step_stops_at_the_variants_per_step()
    {
        store.AddVariants(1, 2, 3);
        var client = new StubClient("Fast");

        var first = await RunStepAsync(null, 45, variantsPerStep: 2, client);
        var second = await RunStepAsync(first.SavedState, 45, variantsPerStep: 2, client);

        Assert.False(first.IsComplete);
        Assert.Equal(1, first.RemainingCount);
        Assert.True(second.IsComplete || second.RemainingCount == 0);
        Assert.Equal(["Name 1", "Name 2", "Name 3"], client.RequestedNames);
    }

    [Fact]
    public async Task A_request_cut_off_by_the_deadline_is_repeated_once_then_skipped()
    {
        store.AddVariants(1, 2);
        var client = new StubClient("Fast") { NeverAnswers = { "Name 1" } };

        client.OnRequest = () => clock.Advance(TimeSpan.FromSeconds(46));
        var first = await RunStepAsync(null, 45, client);
        var second = await RunStepAsync(first.SavedState, 45, client);
        client.OnRequest = null;
        await RunStepAsync(second.SavedState, 45, client);

        Assert.Equal(["Name 1", "Name 1", "Name 2"], client.RequestedNames);
    }

    [Fact]
    public async Task Statistics_are_stored_for_known_names_only_and_a_disabled_source_is_never_asked()
    {
        store.AddVariants(1);
        writer.Identifiers["Name 1"] = 1;
        var statistics = new StubClient("Fast") { SupportsPerItemSeries = false, Statistics = [Statistic("Name 1", 30), Statistic("Unknown", 30)] };
        var disabled = new StubClient("Disabled") { Statistics = [Statistic("Name 1", 7)] };

        await RunToEndAsync(statistics, disabled);

        var row = Assert.Single(writer.Statistics);
        Assert.Equal((1, "Fast", (short)30, 12), (row.VariantIdentifier, row.SourceName, row.WindowDays, row.Volume));
        Assert.Equal(0, disabled.StatisticsRequestCount);
        Assert.Empty(disabled.RequestedNames);
        Assert.Empty(statistics.RequestedNames);
    }

    [Fact]
    public void The_fragment_holds_the_schedule_and_the_settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SourceHistoryImportJob.json"), optional: false)
            .Build();

        var schedule = JobScheduleReader.Read(configuration, "SourceHistoryImportJob");
        Assert.True(schedule.Enabled);
        Assert.Equal(300, schedule.IntervalSeconds);
        Assert.True(schedule.RunAtStartup);
        var options = configuration.GetSection(SourceHistoryImportJobOptions.SectionName).Get<SourceHistoryImportJobOptions>()!;
        Assert.Equal(("cs2", 6, 30, 50), (options.GameSlug, options.StatisticsRefreshHours, options.SeriesRefreshDays, options.VariantsPerStep));
        Assert.Equal((365, 90), (options.MaximumDays, options.MaximumDaysOfOtherVariants));
        Assert.Equal((3, 2), (options.MinimumMarketplacesOfFirstVariants, options.WalkRestartDays));
    }

    [Fact]
    public async Task Another_game_gets_every_fourth_request_until_the_main_game_is_complete()
    {
        store.AddVariants(1, 2, 3, 4);
        store.MostSold["rust"] = [Sold(11, "Rust 11", 5), Sold(12, "Rust 12", 90), Sold(13, "Rust 13", 0) with { IsMostListed = true, ListedValue = 800m }];
        store.MostSold["tf2"] = [Sold(21, "Fortress 21", 1)];
        var client = new StubClient("Shared");

        await RunToEndAsync(client);

        Assert.Equal(["Name 1", "Name 2", "Name 3", "Rust 13", "Name 4", "Fortress 21", "Rust 12", "Rust 11"], client.RequestedNames);
        Assert.Equal(["730", "730", "730", "rust", "730", "tf2", "rust", "rust"], client.RequestedGames);
        Assert.Equal(8, writer.Daily.Count);
    }

    [Fact]
    public async Task A_pause_counts_for_every_game_of_the_source()
    {
        store.AddVariants(1, 2, 3, 4, 5);
        store.MostSold["rust"] = [Sold(11, "Rust 11", 5), Sold(12, "Rust 12", 4)];
        var client = new StubClient("Shared") { Failure = name => name == "Rust 11" ? new ConnectorPausedException("Shared", Now.AddMinutes(4), 429) : null };

        await RunToEndAsync(client);
        Assert.Equal(["Name 1", "Name 2", "Name 3", "Rust 11"], client.RequestedNames);

        clock.Advance(TimeSpan.FromMinutes(5));
        await RunToEndAsync(client);
        Assert.Equal(["Name 4", "Name 5", "Rust 12"], client.RequestedNames.Skip(4));
    }

    [Fact]
    public async Task A_source_with_statistics_only_asks_for_one_game_per_period_of_its_rate_limit()
    {
        store.AddVariants(1);
        var client = new StubClient("Shared") { SupportsPerItemSeries = false };

        await RunToEndAsync(client);
        Assert.Equal(["730"], client.StatisticsGames);

        clock.Advance(TimeSpan.FromSeconds(1));
        await RunToEndAsync(client);
        clock.Advance(TimeSpan.FromSeconds(1));
        await RunToEndAsync(client);
        clock.Advance(TimeSpan.FromSeconds(1));
        await RunToEndAsync(client);
        Assert.Equal(["730", "rust", "tf2"], client.StatisticsGames);
    }

    [Fact]
    public void The_state_of_every_source_and_game_fits_the_saved_state()
    {
        var state = new SourceHistoryImportJobState { CohortKey = "order:traded-value,related-series;open:1,2,3,4,5,90,94;next:5" };
        foreach (var number in Enumerable.Range(0, 12))
        {
            var progress = state.For($"SkinportSalesHistory{number}", "dota2");
            progress.WalkStartedAtUtc = progress.StatisticsImportedAtUtc = progress.LastRequestAtUtc = Now.AddTicks(1234567);
            progress.Position = new VariantPosition(3, false, -12345.678901m, 1234567);
        }

        Assert.InRange(state.Serialise().Length, 1, 3500);
        Assert.Equal(state.Serialise(), SourceHistoryImportJobState.Parse(state.Serialise())!.Serialise());
    }

    private static ImportVariant Sold(int identifier, string name, int saleCount) => new(identifier, identifier * 10, name, true, null, 0m) { SaleCount = saleCount };

    private static SourceWindowStatistic Statistic(string name, short days) => new(name, days, 1m, 3m, 2m, 2m, 12, "USD");

    private async Task<List<JobStepResult>> RunToEndAsync(params StubClient[] clients)
    {
        var results = new List<JobStepResult>();
        do
        {
            Assert.InRange(results.Count, 0, 20);
            results.Add(await RunStepAsync(results.LastOrDefault()?.SavedState, 45, clients));
        }
        while (!results[^1].IsComplete);

        return results;
    }

    private Task<JobStepResult> RunStepAsync(string? savedState, int seconds, params StubClient[] clients) => RunStepAsync(savedState, seconds, 50, clients);

    private Task<JobStepResult> RunStepAsync(string? savedState, int seconds, int variantsPerStep, params StubClient[] clients)
    {
        var options = new SourceHistoryImportJobOptions { GameSlug = "cs2", StatisticsRefreshHours = 6, SeriesRefreshDays = 7, WalkRestartDays = 7, VariantsPerStep = variantsPerStep, MinimumMarketplacesOfFirstVariants = 3, MaximumItemsOfOtherGames = 10, MainGameRequestsPerOtherGameRequest = 3, FailuresBeforePause = 3, FailurePauseMinutes = 60, MaximumDays = 365, MaximumDaysOfOtherVariants = 90 };
        var job = new Job(clients, store, writer, new StubConnectorOptions(), Options.Create(options), clock, NullLogger<Job>.Instance);
        var now = clock.GetUtcNow().UtcDateTime;
        return job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(seconds), now, null, savedState), CancellationToken.None);
    }

    private sealed class StubClient(string sourceName) : ISourceHistoryClient
    {
        public string SourceName => sourceName;

        public bool SupportsPerItemSeries { get; init; } = true;

        public List<string> RequestedNames { get; } = [];

        public List<string> RequestedGames { get; } = [];

        public IReadOnlyList<DateOnly> Days { get; init; } = [new DateOnly(2026, 12, 1)];

        public HashSet<string> EmptyNames { get; } = [];

        public HashSet<string> NeverAnswers { get; } = [];

        public IReadOnlyList<SourceWindowStatistic> Statistics { get; init; } = [];

        public int StatisticsRequestCount { get; private set; }

        public List<string> StatisticsGames { get; } = [];

        public Func<string, Exception?>? Failure { get; init; }

        public Action? OnRequest { get; set; }

        public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)
        {
            RequestedNames.Add(marketHashName);
            RequestedGames.Add(gameSlug);
            OnRequest?.Invoke();
            if (NeverAnswers.Contains(marketHashName))
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            if (Failure?.Invoke(marketHashName) is { } failure)
            {
                throw failure;
            }

            return EmptyNames.Contains(marketHashName) ? [] : [.. Days.Select(day => new SourceDailyPoint(day, "MedianSale", 2.5m, "EUR", 4))];
        }

        /// <summary>Items whose series the source sends along with that of the requested item.</summary>
        public Dictionary<string, string[]> RelatedNames { get; } = [];

        public async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> GetDailySeriesWithRelatedAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)
        {
            var series = await GetDailySeriesAsync(gameSlug, marketHashName, cancellationToken);
            return RelatedNames.GetValueOrDefault(marketHashName, []).Append(marketHashName).ToDictionary(name => name, _ => series);
        }

        public Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken)
        {
            StatisticsRequestCount++;
            StatisticsGames.Add(gameSlug);
            return Task.FromResult(Statistics);
        }
    }

    private sealed class StubStore : ISourceHistoryImportStore
    {
        public List<ImportVariant> Variants { get; } = [];

        public CohortPages Pages { get; set; } = new("open:;next:1", []);

        public HashSet<(string SourceName, int VariantIdentifier)> Fresh { get; } = [];

        public string? Progress { get; set; }

        /// <summary>Variants of their own items (identifier × 10), the first with the largest capitalisation.</summary>
        public void AddVariants(params int[] identifiers) =>
            Variants.AddRange(identifiers.Select(identifier => new ImportVariant(identifier, identifier * 10, $"Name {identifier}", true, null, 1000m - identifier)));

        public Task<ImportGame?> ReadGameAsync(string gameSlug, CancellationToken cancellationToken) =>
            Task.FromResult<ImportGame?>(gameSlug == "cs2" ? new ImportGame(1, gameSlug, "730") : new ImportGame(gameSlug == "rust" ? (short)2 : (short)3, gameSlug, gameSlug));

        public Dictionary<string, ImportVariant[]> MostSold { get; } = [];

        public Task<IReadOnlyList<ImportVariant>> ReadVariantsOfOtherGameAsync(short gameIdentifier, int mostListedCount, int maximumCount, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportVariant>>(MostSold.GetValueOrDefault(gameIdentifier == 2 ? "rust" : "tf2", []));

        public Task<IReadOnlyList<ImportVariant>> ReadVariantsAsync(short gameIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportVariant>>(Variants);

        public Task<CohortPages> ReadCohortPagesAsync(short gameIdentifier, CancellationToken cancellationToken) => Task.FromResult(Pages);

        public Task<IReadOnlySet<int>> ReadFreshVariantsAsync(string sourceName, IReadOnlyList<int> variantIdentifiers, DateTime importedSinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<int>>(variantIdentifiers.Where(identifier => Fresh.Contains((sourceName, identifier))).ToHashSet());

        public Dictionary<int, SourceItemOutfit> Outfits { get; } = [];

        public Task WriteOutfitAsync(int variantIdentifier, SourceItemOutfit outfit, CancellationToken cancellationToken)
        {
            Outfits[variantIdentifier] = outfit;
            return Task.CompletedTask;
        }

        public Task<string?> ReadProgressAsync(CancellationToken cancellationToken) => Task.FromResult(Progress);

        public Task WriteProgressAsync(string progress, DateTime nowUtc, CancellationToken cancellationToken)
        {
            Progress = progress;
            return Task.CompletedTask;
        }
    }

    private sealed class StubWriter : ISourceHistoryWriter
    {
        public List<SourcePriceDaily> Daily { get; } = [];

        public List<SourceSalesStatistic> Statistics { get; } = [];

        public Dictionary<string, long> Identifiers { get; } = new(StringComparer.Ordinal);

        public Task UpsertDailyAsync(IReadOnlyList<SourcePriceDaily> rows, CancellationToken cancellationToken)
        {
            Daily.AddRange(rows);
            return Task.CompletedTask;
        }

        public Task UpsertStatisticsAsync(IReadOnlyList<SourceSalesStatistic> rows, CancellationToken cancellationToken)
        {
            Statistics.AddRange(rows);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyDictionary<string, long>> GetVariantIdentifiersAsync(string gameSlug, IReadOnlyCollection<string> marketHashNames, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, long>>(Identifiers);
    }

    /// <summary>Every source is enabled with one request per second, except <c>Slow</c> (one per 12 seconds) and <c>Disabled</c>.</summary>
    private sealed class StubConnectorOptions : IOptionsMonitor<ConnectorOptions>
    {
        public ConnectorOptions CurrentValue => Get(null);

        public ConnectorOptions Get(string? name) => new()
        {
            Enabled = name != "Disabled",
            RateLimit = new ConnectorRateLimitOptions { TokenLimit = 1, TokensPerPeriod = 1, PeriodSeconds = name == "Slow" ? 12 : 1 },
            Games = name == "Shared" ? new() { ["rust"] = new() { Enabled = true }, ["tf2"] = new() { Enabled = true }, ["dota2"] = new() } : [],
        };

        public IDisposable? OnChange(Action<ConnectorOptions, string?> listener) => null;
    }
}
