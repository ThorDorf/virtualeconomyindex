using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateImportJob;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExchangeRateImportJobTests : IClassFixture<ExchangeRateImportJobDatabaseReset>
{
    private static readonly DateOnly SampleDay = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);

    private static readonly string[] ScheduleKeys = ["IntervalSeconds", "DailyAtUtc"];

    private readonly DatabaseFixture fixture;

    public ExchangeRateImportJobTests(DatabaseFixture fixture, ExchangeRateImportJobDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
    }

    [Fact]
    public async Task AnEmptyTableLoadsTheNinetyDayFile()
    {
        await EmptyTableAsync();
        var source = new FakeExchangeRateSource(
            [Rate(SampleDay, "USD", 1.1m)],
            [Rate(SampleDay.AddDays(-1), "USD", 1.2m), Rate(SampleDay.AddDays(-1), "DKK", 7.2m), Rate(SampleDay, "USD", 1.1m), Rate(SampleDay, "DKK", 7.7m)]);

        var result = await RunAsync(source, new ExchangeRateImportJobParts());

        Assert.Equal(1, source.LastNinetyDaysCallCount);
        Assert.Equal(0, source.LatestCallCount);
        Assert.Equal(4, result.ProcessedCount);
        Assert.Equal(2, await CountAsync(SampleDay));
    }

    [Fact]
    public async Task AFilledTableLoadsOnlyTheLatestFile()
    {
        var source = new FakeExchangeRateSource([Rate(SampleDay, "USD", 1.1m)]);

        await RunAsync(source, new ExchangeRateImportJobParts());

        Assert.Equal(1, source.LatestCallCount);
        Assert.Equal(0, source.LastNinetyDaysCallCount);
    }

    [Fact]
    public async Task TheEuroRowIsOneDividedByTheDollarRateOfTheSameDate()
    {
        await EmptyTableAsync();
        var source = new FakeExchangeRateSource([Rate(SampleDay, "EUR", 1m), Rate(SampleDay, "USD", 1.25m), Rate(SampleDay, "DKK", 7.5m)]);

        await RunAsync(source, new ExchangeRateImportJobParts());

        Assert.Equal(0.8m, await ReadAsync("EUR", SampleDay));
        Assert.Equal(6m, await ReadAsync("DKK", SampleDay));
        Assert.Equal(1m, await ReadAsync("USD", SampleDay));
    }

    [Fact]
    public async Task ACurrencyThatIsNotInTheCurrenciesTableIsSkipped()
    {
        await EmptyTableAsync();
        var source = new FakeExchangeRateSource([Rate(SampleDay, "USD", 1.25m), Rate(SampleDay, "XXX", 3m)]);

        var result = await RunAsync(source, new ExchangeRateImportJobParts());

        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(1, await CountAsync(SampleDay));
    }

    [Fact]
    public async Task ASecondRunWithTheSameRatesChangesNoRow()
    {
        await EmptyTableAsync();
        var source = new FakeExchangeRateSource([Rate(SampleDay, "USD", 1.25m), Rate(SampleDay, "DKK", 7.5m)]);

        var first = await RunAsync(source, new ExchangeRateImportJobParts());
        var importedAtAfterFirst = await ImportedAtAsync("DKK", SampleDay);
        var second = await RunAsync(source, new ExchangeRateImportJobParts { Name = "ExchangeRateSecondImportJob", TimeProvider = LaterClock() });

        Assert.Equal(2, first.ProcessedCount);
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(importedAtAfterFirst, await ImportedAtAsync("DKK", SampleDay));
        Assert.Equal(2, await CountAsync(SampleDay));
    }

    [Fact]
    public async Task ADisabledSourceSendsNothingAndWritesNothing()
    {
        var before = await TotalCountAsync();
        var source = new FakeExchangeRateSource([Rate(SampleDay, "USD", 1.25m)]);

        var result = await RunAsync(source, new ExchangeRateImportJobParts { Enabled = false });

        Assert.Equal("disabled", result.Summary);
        Assert.True(result.IsComplete);
        Assert.Equal(0, source.LatestCallCount + source.LastNinetyDaysCallCount);
        Assert.Equal(before, await TotalCountAsync());
    }

    [Fact]
    public async Task ANewestRateOlderThanTheMaximumAgeFailsAfterWriting()
    {
        await EmptyTableAsync();
        var staleDay = SampleDay.AddDays(-5);
        var source = new FakeExchangeRateSource([Rate(staleDay, "USD", 1.25m), Rate(staleDay, "DKK", 7.5m)]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(source, new ExchangeRateImportJobParts()));

        Assert.Equal(2, await CountAsync(staleDay));
    }

    [Fact]
    public async Task ANewestRateAtTheMaximumAgeDoesNotFail()
    {
        await EmptyTableAsync();
        var edgeDay = SampleDay.AddDays(-4);
        var source = new FakeExchangeRateSource([Rate(edgeDay, "USD", 1.25m)]);

        var result = await RunAsync(source, new ExchangeRateImportJobParts());

        Assert.True(result.IsComplete);
    }

    [Fact]
    public void BothJobNamesResolveAndRunUnderTheirOwnNames()
    {
        using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IExchangeRateSource>(new FakeExchangeRateSource([]));
            services.AddExchangeRateImportJob(fixture.SampleConfiguration);
        });
        using var scope = provider.CreateScope();

        var names = scope.ServiceProvider.GetServices<IBackgroundJob>().Select(job => job.Name).Order().ToList();

        Assert.Equal(["ExchangeRateImportJob", "ExchangeRateSecondImportJob"], names);
    }

    [Fact]
    public async Task TheFragmentSetsExactlyOneScheduleKeyPerJob()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ExchangeRateImportJob.json"), optional: false)
            .Build();

        foreach (var name in new[] { "ExchangeRateImportJob", "ExchangeRateSecondImportJob" })
        {
            var section = configuration.GetSection($"Jobs:{name}");
            Assert.Equal("true", section["Enabled"], ignoreCase: true);
            var scheduleKeys = ScheduleKeys.Count(key => section[key] is not null);
            Assert.Equal(1, scheduleKeys);
        }

        Assert.Equal("15:30", configuration["Jobs:ExchangeRateImportJob:DailyAtUtc"]);
        Assert.Equal("17:30", configuration["Jobs:ExchangeRateSecondImportJob:DailyAtUtc"]);
        Assert.Equal("true", configuration["Jobs:ExchangeRateImportJob:RunAtStartup"], ignoreCase: true);
        Assert.Equal("4", configuration["ExchangeRates:MaximumAgeDays"]);
        await Task.CompletedTask;
    }

    private static EuroReferenceRate Rate(DateOnly date, string code, decimal rate) => new(date, code, rate);

    private static FakeTimeProvider LaterClock() => new(new DateTimeOffset(DatabaseFixture.SampleNowUtc.AddHours(2)));

    private async Task<JobStepResult> RunAsync(FakeExchangeRateSource source, ExchangeRateImportJobParts parts)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var connectorOptions = new TestOptionsMonitor(new ConnectorOptions { Enabled = parts.Enabled });
        var options = Options.Create(new ExchangeRateImportJobOptions { MaximumAgeDays = 4 });
        var timeProvider = parts.TimeProvider ?? fixture.TimeProvider;
        var logger = NullLogger<VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob.ExchangeRateImportJob>.Instance;
        VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob.ExchangeRateImportJob job = parts.Name == "ExchangeRateSecondImportJob"
            ? (VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob.ExchangeRateImportJob)new ExchangeRateSecondImportJob(database, source, connectorOptions, options, timeProvider, logger)
            : new VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob.ExchangeRateImportJob(database, source, connectorOptions, options, timeProvider, logger);
        Assert.Equal(parts.Name, job.Name);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var context = new JobStepContext(1, now, now.AddSeconds(45), now, null, null);
        return await job.RunStepAsync(context, CancellationToken.None);
    }

    private async Task EmptyTableAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        await database.Set<ExchangeRate>().ExecuteDeleteAsync();
    }

    private async Task<int> CountAsync(DateOnly date)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>().CountAsync(rate => rate.RateDate == date);
    }

    private async Task<int> TotalCountAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        return await provider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<ExchangeRate>().CountAsync();
    }

    private async Task<decimal> ReadAsync(string code, DateOnly date)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        return await database.Set<ExchangeRate>().Where(rate => rate.RateDate == date && rate.Currency!.Code == code)
            .Select(rate => rate.UnitsPerUnitedStatesDollar).SingleAsync();
    }

    private async Task<DateTime> ImportedAtAsync(string code, DateOnly date)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        return await database.Set<ExchangeRate>().Where(rate => rate.RateDate == date && rate.Currency!.Code == code)
            .Select(rate => rate.ImportedAtUtc).SingleAsync();
    }

    private sealed class ExchangeRateImportJobParts
    {
        public bool Enabled { get; init; } = true;

        public string Name { get; init; } = "ExchangeRateImportJob";

        public FakeTimeProvider? TimeProvider { get; init; }
    }

    private sealed class TestOptionsMonitor(ConnectorOptions value) : IOptionsMonitor<ConnectorOptions>
    {
        public ConnectorOptions CurrentValue => value;

        public ConnectorOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<ConnectorOptions, string?> listener) => null;
    }
}
