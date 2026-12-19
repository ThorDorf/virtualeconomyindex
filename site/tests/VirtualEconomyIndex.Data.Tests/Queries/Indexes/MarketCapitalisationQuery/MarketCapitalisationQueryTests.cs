using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Indexes;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketCapitalisationQueryTests : IAsyncLifetime
{
    private const int GameIdentifier = 1;
    private const string GameSnapshotsSql =
        "SELECT * FROM market_capitalisation_snapshots WHERE scope_type = 'Game' AND scope_identifier = 1 AND snapshot_at_utc >= '2026-12-01'";

    // The sample data holds 120 daily closes, the first on 2026-09-04 00:00 and the last on 2027-01-01 00:00, and 48 hourly rows
    // ending at the sample time. The range below covers all of them.
    private static readonly DateTime RangeStartUtc = new(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime RangeEndUtc = DatabaseFixture.SampleNowUtc;

    private readonly DatabaseFixture fixture;

    public MarketCapitalisationQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task DailyClosesOfTheGameOverOneHundredTwentyDaysAreAscendingAndComplete()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        var result = await query.GetAsync(CapitalisationScopeType.Game, GameIdentifier, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(CapitalisationScopeType.Game, result.ScopeType);
        Assert.Equal(GameIdentifier, result.ScopeIdentifier);
        Assert.Equal(120, result.Snapshots.Count);
        Assert.All(result.Snapshots, point => Assert.True(point.IsDailyClose));
        Assert.All(result.Snapshots, point => Assert.Equal(TimeSpan.Zero, point.SnapshotAtUtc.TimeOfDay));
        Assert.True(result.Snapshots.Zip(result.Snapshots.Skip(1)).All(pair => pair.First.SnapshotAtUtc < pair.Second.SnapshotAtUtc));
        Assert.Equal(new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc), result.Snapshots[0].SnapshotAtUtc);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), result.Snapshots[^1].SnapshotAtUtc);
    }

    [Fact]
    public async Task WithoutDailyClosesOnlyTheHourlyRowsAreIncluded()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        var result = await query.GetAsync(CapitalisationScopeType.Game, GameIdentifier, RangeStartUtc, RangeEndUtc, false, CancellationToken.None);

        Assert.NotNull(result);
        var hourlyRows = result.Snapshots.Where(point => !point.IsDailyClose).ToList();
        // The 48 hourly rows, less the two that fall on midnight and are already daily closes.
        Assert.Equal(46, hourlyRows.Count);
        Assert.Equal(166, result.Snapshots.Count);
        Assert.True(result.Snapshots.Zip(result.Snapshots.Skip(1)).All(pair => pair.First.SnapshotAtUtc < pair.Second.SnapshotAtUtc));
    }

    [Fact]
    public async Task UnknownCategoryReturnsNull()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        var result = await query.GetAsync(CapitalisationScopeType.Category, 9999, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task ScopeWithNoRowInTheRangeReturnsAnEmptyList()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        var result = await query.GetAsync(
            CapitalisationScopeType.Game,
            GameIdentifier,
            new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2030, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            true,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.Snapshots);
    }

    [Fact]
    public async Task StatementCountIsAtMostTwoForFoundAndUnknownScopes()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        fixture.StatementCounter.Reset();
        _ = await query.GetAsync(CapitalisationScopeType.Game, GameIdentifier, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);
        Assert.True(fixture.StatementCounter.Count <= 2, $"Found scope used {fixture.StatementCounter.Count} statements.");

        fixture.StatementCounter.Reset();
        _ = await query.GetAsync(CapitalisationScopeType.Category, 9999, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);
        Assert.True(fixture.StatementCounter.Count <= 2, $"Unknown scope used {fixture.StatementCounter.Count} statements.");
    }

    [Fact]
    public async Task SecondCallWithTheSameInputsIsServedFromTheCache()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IMarketCapitalisationQuery>();

        var first = await query.GetAsync(CapitalisationScopeType.Game, GameIdentifier, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);

        fixture.StatementCounter.Reset();
        var second = await query.GetAsync(CapitalisationScopeType.Game, GameIdentifier, RangeStartUtc, RangeEndUtc, true, CancellationToken.None);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first.Snapshots, second.Snapshots);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task RangeLookupUsesThePrimaryKey()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMarketCapitalisationQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(context, GameSnapshotsSql, "market_capitalisation_snapshots", "PRIMARY");
    }
}
