using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Indexes;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexListQueryTests
{
    private const int SparklineDayCount = 90;

    private readonly DatabaseFixture fixture;

    public IndexListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IIndexListQuery>());
    }

    [Fact]
    public async Task ListsTheTwoLiveIndexesOrderedByIdentifier()
    {
        var list = await GetAsync();

        Assert.Equal(2, list.Indexes.Count);
        Assert.Equal(list.Indexes.Select(entry => entry.Identifier).Order().ToArray(), list.Indexes.Select(entry => entry.Identifier).ToArray());
        Assert.Equal(["cs2-100", "cs2-case-index"], list.Indexes.Select(entry => entry.Slug).ToArray());
        Assert.All(list.Indexes, entry => Assert.Equal("cs2", entry.GameSlug));
    }

    [Fact]
    public async Task CounterStrikeHundredHasValueChangeAndNinetyPointSparkline()
    {
        var list = await GetAsync();
        var entry = Assert.Single(list.Indexes, candidate => candidate.Slug == "cs2-100");

        Assert.Equal(1042.37m, entry.CurrentValue);
        Assert.Equal(1038.11m, entry.PreviousCloseValue);
        Assert.Equal(0.4104m, entry.Change24HoursPercent);
        Assert.NotNull(entry.CurrentValueAtUtc);
        Assert.Equal(DateTimeKind.Utc, entry.CurrentValueAtUtc.Value.Kind);

        Assert.Equal(SparklineDayCount, entry.Sparkline.Count);
        Assert.Equal(entry.Sparkline.Select(point => point.Date).Order().ToArray(), entry.Sparkline.Select(point => point.Date).ToArray());
        Assert.Equal(new DateOnly(2026, 12, 31), entry.Sparkline[^1].Date);
        Assert.Equal(1038.11m, entry.Sparkline[^1].Value);
    }

    [Fact]
    public async Task WeekAndMonthChangesCompareWithTheFinalDailyValueOfThatDate()
    {
        var list = await GetAsync();
        var entry = Assert.Single(list.Indexes, candidate => candidate.Slug == "cs2-100");

        var weekAgo = await DailyValueAsync(1, "2026-12-25");
        var monthAgo = await DailyValueAsync(1, "2026-12-02");

        Assert.Equal(Math.Round((1042.37m - weekAgo) / weekAgo * 100m, 4, MidpointRounding.AwayFromZero), entry.Change7DaysPercent);
        Assert.Equal(Math.Round((1042.37m - monthAgo) / monthAgo * 100m, 4, MidpointRounding.AwayFromZero), entry.Change30DaysPercent);
    }

    [Fact]
    public async Task DraftIndexIsAbsent()
    {
        await ExecuteAsync("UPDATE indexes SET status = 'Draft' WHERE slug = 'cs2-case-index'");

        try
        {
            var list = await GetAsync();

            var entry = Assert.Single(list.Indexes);
            Assert.Equal("cs2-100", entry.Slug);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task NoLiveIndexGivesAnEmptyListNotNull()
    {
        await ExecuteAsync("UPDATE indexes SET status = 'Draft'");

        try
        {
            var list = await GetAsync();

            Assert.NotNull(list);
            Assert.Empty(list.Indexes);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UncachedReadRunsAtMostTwoStatementsAndCachedReadNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IIndexListQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var second = await query.GetAsync(CancellationToken.None);

        Assert.True(uncachedCount <= 2, $"The query ran {uncachedCount} statements.");
        Assert.Equal(first.Indexes.Select(entry => entry.Slug), second.Indexes.Select(entry => entry.Slug));
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesThePrimaryKeyOfIndexValues()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM index_values WHERE index_identifier = 1 AND granularity = 'Daily' AND period_start_utc >= '2026-10-01'",
            "index_values",
            "PRIMARY");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddIndexListQuery(fixture.SampleConfiguration));

    private async Task<IndexListReadModel> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IIndexListQuery>().GetAsync(CancellationToken.None);
    }

    private async Task<decimal> DailyValueAsync(int indexIdentifier, string periodStartDate)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statement is a constant; values are parameters.
        await using var command = new MySqlCommand(
            "SELECT value FROM index_values WHERE index_identifier = @indexIdentifier AND granularity = 'Daily' AND period_start_utc = @periodStartUtc",
            connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@periodStartUtc", DateTime.Parse(periodStartDate, CultureInfo.InvariantCulture));
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
