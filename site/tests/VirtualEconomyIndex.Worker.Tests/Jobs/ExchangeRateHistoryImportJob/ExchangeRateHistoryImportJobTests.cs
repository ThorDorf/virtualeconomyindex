using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateHistoryImportJob;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExchangeRateHistoryImportJobTests : IClassFixture<ExchangeRateHistoryImportJobDatabaseReset>
{
    private static readonly DateOnly March16 = new(2020, 3, 16);

    private readonly DatabaseFixture fixture;

    public ExchangeRateHistoryImportJobTests(DatabaseFixture fixture, ExchangeRateHistoryImportJobDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
    }

    [Fact]
    public async Task AFirstRunReadsTheFullHistoryAndConvertsTheRateOf2020March16ToDollars()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource(History());

        var result = await RunAsync(source, previousSuccess: null, savedState: null);

        Assert.True(result.IsComplete);
        Assert.Equal(1, source.FullHistoryCallCount);
        Assert.Equal(0, source.LastNinetyDaysCallCount);
        Assert.Equal(1m, await ReadAsync("USD", March16));
        Assert.Equal(Math.Round(7.9m / 1.1130m, 8, MidpointRounding.AwayFromZero), await ReadAsync("DKK", March16));
        Assert.Equal(6, await TotalCountAsync());
    }

    [Fact]
    public async Task ALaterRunReadsOnlyTheLastNinetyDays()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource(History(), [Rate(March16, "USD", 1.2m), Rate(March16, "DKK", 7.5m)]);

        await RunAsync(source, previousSuccess: DateTime.UtcNow, savedState: null);

        Assert.Equal(0, source.FullHistoryCallCount);
        Assert.Equal(1, source.LastNinetyDaysCallCount);
        Assert.Equal(2, await TotalCountAsync());
    }

    [Fact]
    public async Task ASecondRunChangesNoRow()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource(History());
        await RunAsync(source, previousSuccess: null, savedState: null);
        var importedAtAfterFirst = await ImportedAtAsync("DKK", March16);

        await RunAsync(source, previousSuccess: null, savedState: null, clock: new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc.AddHours(3))));

        Assert.Equal(importedAtAfterFirst, await ImportedAtAsync("DKK", March16));
        Assert.Equal(6, await TotalCountAsync());
    }

    [Fact]
    public async Task AChangedValueIsUpdatedWithANewImportTime()
    {
        await EmptyTableAsync();
        await RunAsync(new FakeHistorySource(History()), previousSuccess: null, savedState: null);
        var importedAtAfterFirst = await ImportedAtAsync("DKK", March16);
        var changed = new FakeHistorySource([Rate(March16, "USD", 1.1130m), Rate(March16, "DKK", 8.5m)]);

        await RunAsync(changed, previousSuccess: null, savedState: null, clock: new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc.AddHours(3))));

        Assert.NotEqual(importedAtAfterFirst, await ImportedAtAsync("DKK", March16));
        Assert.Equal(Math.Round(8.5m / 1.1130m, 8, MidpointRounding.AwayFromZero), await ReadAsync("DKK", March16));
    }

    [Fact]
    public async Task APassedDeadlineStopsAfterOneBatchAndTheNextStepContinuesFromTheSavedDate()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource(History());

        var first = await RunAsync(source, previousSuccess: null, savedState: null, batchRowCount: 2, deadlineOffsetSeconds: -1);

        Assert.False(first.IsComplete);
        Assert.Equal("1999-01-04", first.SavedState);
        Assert.Equal(2, first.RemainingCount);
        Assert.Equal(2, await TotalCountAsync());

        var second = await RunAsync(source, previousSuccess: null, savedState: first.SavedState, batchRowCount: 2);

        Assert.True(second.IsComplete);
        Assert.Equal(6, await TotalCountAsync());
    }

    [Fact]
    public async Task ACurrencyThatIsNotInTheCurrenciesTableIsSkipped()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource([Rate(March16, "USD", 1.1130m), Rate(March16, "XXX", 3m)]);

        var result = await RunAsync(source, previousSuccess: null, savedState: null);

        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(1, await TotalCountAsync());
    }

    [Fact]
    public async Task ADisabledSourceReadsAndWritesNothing()
    {
        await EmptyTableAsync();
        var source = new FakeHistorySource(History());

        var result = await RunAsync(source, previousSuccess: null, savedState: null, enabled: false);

        Assert.Equal("disabled", result.Summary);
        Assert.Equal(0, source.FullHistoryCallCount + source.LastNinetyDaysCallCount);
        Assert.Equal(0, await TotalCountAsync());
    }

    [Fact]
    public void TheJobResolvesUnderItsOwnName()
    {
        using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IExchangeRateSource>(new FakeHistorySource([]));
            services.AddExchangeRateHistoryImportJob(fixture.SampleConfiguration);
        });
        using var scope = provider.CreateScope();

        Assert.Contains(scope.ServiceProvider.GetServices<IBackgroundJob>(), job => job.Name == "ExchangeRateHistoryImportJob");
    }

    [Fact]
    public void TheFragmentSetsTheScheduleAndTheBatchSize()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ExchangeRateHistoryImportJob.json"), optional: false)
            .Build();

        var section = configuration.GetSection("Jobs:ExchangeRateHistoryImportJob");
        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Equal("16:30", section["DailyAtUtc"]);
        Assert.Null(section["IntervalSeconds"]);
        Assert.Equal("true", section["RunAtStartup"], ignoreCase: true);
        Assert.Equal("1000", configuration["ExchangeRateHistory:BatchRowCount"]);
    }

    private static EuroReferenceRate Rate(DateOnly date, string code, decimal rate) => new(date, code, rate);

    private static List<EuroReferenceRate> History() =>
    [
        Rate(new DateOnly(1999, 1, 4), "USD", 1.1789m),
        Rate(new DateOnly(1999, 1, 4), "DKK", 7.4501m),
        Rate(March16, "USD", 1.1130m),
        Rate(March16, "DKK", 7.9m),
        Rate(new DateOnly(2020, 3, 17), "USD", 1.1100m),
        Rate(new DateOnly(2020, 3, 17), "DKK", 7.8m),
    ];

    private async Task<JobStepResult> RunAsync(
        FakeHistorySource source,
        DateTime? previousSuccess,
        string? savedState,
        bool enabled = true,
        FakeTimeProvider? clock = null,
        int batchRowCount = 1000,
        int deadlineOffsetSeconds = 45)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var dataSource = provider.GetRequiredService<MySqlDataSource>();
        var timeProvider = clock ?? fixture.TimeProvider;
        var job = new VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob.ExchangeRateHistoryImportJob(
            database,
            dataSource,
            source,
            new TestOptionsMonitor(new ConnectorOptions { Enabled = enabled }),
            Options.Create(new ExchangeRateHistoryImportJobOptions { BatchRowCount = batchRowCount }),
            timeProvider,
            NullLogger<VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob.ExchangeRateHistoryImportJob>.Instance);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var context = new JobStepContext(1, now, now.AddSeconds(deadlineOffsetSeconds), now, previousSuccess, savedState);
        return await job.RunStepAsync(context, CancellationToken.None);
    }

    private async Task EmptyTableAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>().ExecuteDeleteAsync();
    }

    private async Task<int> TotalCountAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>().CountAsync();
    }

    private async Task<decimal> ReadAsync(string code, DateOnly date)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>()
            .Where(rate => rate.RateDate == date && rate.Currency!.Code == code)
            .Select(rate => rate.UnitsPerUnitedStatesDollar).SingleAsync();
    }

    private async Task<DateTime> ImportedAtAsync(string code, DateOnly date)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>()
            .Where(rate => rate.RateDate == date && rate.Currency!.Code == code)
            .Select(rate => rate.ImportedAtUtc).SingleAsync();
    }

    private sealed class FakeHistorySource(IReadOnlyList<EuroReferenceRate> fullHistory, IReadOnlyList<EuroReferenceRate>? lastNinetyDays = null) : IExchangeRateSource
    {
        public int FullHistoryCallCount { get; private set; }

        public int LastNinetyDaysCallCount { get; private set; }

        public Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken cancellationToken) => Task.FromResult(fullHistory);

        public Task<IReadOnlyList<EuroReferenceRate>> GetLast90DaysAsync(CancellationToken cancellationToken)
        {
            LastNinetyDaysCallCount++;
            return Task.FromResult(lastNinetyDays ?? fullHistory);
        }

        public Task<IReadOnlyList<EuroReferenceRate>> GetFullHistoryAsync(CancellationToken cancellationToken)
        {
            FullHistoryCallCount++;
            return Task.FromResult(fullHistory);
        }
    }

    private sealed class TestOptionsMonitor(ConnectorOptions value) : IOptionsMonitor<ConnectorOptions>
    {
        public ConnectorOptions CurrentValue => value;

        public ConnectorOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<ConnectorOptions, string?> listener) => null;
    }
}
