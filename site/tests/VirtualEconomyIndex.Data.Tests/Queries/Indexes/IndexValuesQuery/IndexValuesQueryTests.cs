using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Indexes;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexValuesQueryTests
{
    private const string CounterStrike2HundredSlug = "cs2-100";
    private const int MissingIndexIdentifier = 9999;

    private readonly DatabaseFixture fixture;

    public IndexValuesQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ReturnsOneHundredTwentyFinalDailyValuesAscending()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var provider = CreateProvider();

        var readModel = await provider.GetRequiredService<IIndexValuesQuery>().GetAsync(
            indexIdentifier,
            new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            IndexValueGranularity.Daily,
            CancellationToken.None);

        Assert.NotNull(readModel);
        Assert.Equal(indexIdentifier, readModel.IndexIdentifier);
        Assert.Equal(IndexValueGranularity.Daily, readModel.Granularity);
        Assert.Equal(120, readModel.Values.Count);
        Assert.All(readModel.Values, point => Assert.True(point.IsFinal));
        Assert.All(readModel.Values, point => Assert.Equal(DateTimeKind.Utc, point.PeriodStartUtc.Kind));
        Assert.All(readModel.Values, point => Assert.Equal(0, point.PeriodStartUtc.TimeOfDay.Ticks));
        Assert.Equal(readModel.Values.OrderBy(point => point.PeriodStartUtc).Select(point => point.PeriodStartUtc), readModel.Values.Select(point => point.PeriodStartUtc));
        Assert.Equal(new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc), readModel.Values[0].PeriodStartUtc);
        Assert.Equal(new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc), readModel.Values[^1].PeriodStartUtc);
        Assert.All(readModel.Values, point => Assert.NotNull(point.OpenValue));
    }

    [Fact]
    public async Task ReturnsFortyEightHourlyValuesOverTwoDays()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var provider = CreateProvider();

        var readModel = await provider.GetRequiredService<IIndexValuesQuery>().GetAsync(
            indexIdentifier,
            new DateTime(2026, 12, 30, 13, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            IndexValueGranularity.Hourly,
            CancellationToken.None);

        Assert.NotNull(readModel);
        Assert.Equal(IndexValueGranularity.Hourly, readModel.Granularity);
        Assert.Equal(48, readModel.Values.Count);
        Assert.Equal(readModel.Values.OrderBy(point => point.PeriodStartUtc).Select(point => point.PeriodStartUtc), readModel.Values.Select(point => point.PeriodStartUtc));
        Assert.Equal(new DateTime(2026, 12, 30, 13, 0, 0, DateTimeKind.Utc), readModel.Values[0].PeriodStartUtc);
        Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), readModel.Values[^1].PeriodStartUtc);
        Assert.All(readModel.Values, point => Assert.Null(point.OpenValue));
        Assert.All(readModel.Values, point => Assert.Null(point.HighValue));
        Assert.All(readModel.Values, point => Assert.Null(point.LowValue));
    }

    [Fact]
    public async Task EmptyRangeGivesEmptyList()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var provider = CreateProvider();

        var readModel = await provider.GetRequiredService<IIndexValuesQuery>().GetAsync(
            indexIdentifier,
            new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2020, 1, 31, 0, 0, 0, DateTimeKind.Utc),
            IndexValueGranularity.Daily,
            CancellationToken.None);

        Assert.NotNull(readModel);
        Assert.Empty(readModel.Values);
    }

    [Fact]
    public async Task UnknownIndexGivesNull()
    {
        await using var provider = CreateProvider();

        var readModel = await provider.GetRequiredService<IIndexValuesQuery>().GetAsync(
            MissingIndexIdentifier,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            IndexValueGranularity.Daily,
            CancellationToken.None);

        Assert.Null(readModel);
    }

    [Fact]
    public async Task RejectsRangeThatEndsBeforeItStarts()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var provider = CreateProvider();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => provider.GetRequiredService<IIndexValuesQuery>().GetAsync(
            indexIdentifier,
            new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            IndexValueGranularity.Daily,
            CancellationToken.None));
    }

    [Fact]
    public async Task UncachedReadStaysWithinTwoStatementsAndCachedReadRunsNone()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IIndexValuesQuery>();
        DateTime from = new(2026, 12, 30, 13, 0, 0, DateTimeKind.Utc);
        DateTime to = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        fixture.StatementCounter.Reset();
        var uncached = await query.GetAsync(indexIdentifier, from, to, IndexValueGranularity.Hourly, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(indexIdentifier, from, to, IndexValueGranularity.Hourly, CancellationToken.None);

        Assert.True(uncachedCount <= 2, $"Expected at most 2 statements, ran {uncachedCount}.");
        Assert.NotNull(uncached);
        Assert.NotNull(cached);
        Assert.Equal(uncached.IndexIdentifier, cached.IndexIdentifier);
        Assert.Equal(uncached.Granularity, cached.Granularity);
        Assert.Equal(uncached.Values, cached.Values);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task HourlyRangeUsesThePrimaryKey()
    {
        short indexIdentifier = await ResolveIndexIdentifierAsync();
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            $"SELECT * FROM index_values WHERE index_identifier = {indexIdentifier} AND granularity = 'Hourly' AND period_start_utc BETWEEN '2026-12-30' AND '2027-01-01'",
            "index_values",
            "PRIMARY");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<IndexValuesQuery>(scope.ServiceProvider.GetRequiredService<IIndexValuesQuery>());
    }

    private async Task<short> ResolveIndexIdentifierAsync()
    {
        await using var context = fixture.CreateContext();
        return await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.Slug == CounterStrike2HundredSlug)
            .Select(index => index.Identifier)
            .SingleAsync();
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddIndexValuesQuery(fixture.SampleConfiguration));
}
