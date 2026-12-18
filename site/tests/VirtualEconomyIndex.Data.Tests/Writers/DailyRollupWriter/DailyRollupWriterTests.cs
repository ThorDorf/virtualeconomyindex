using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.DailyRollupWriter;

[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DailyRollupWriterTests : IAsyncLifetime
{
    private const int VariantIdentifier = 1;
    private const int MarketplaceIdentifier = 1;

    private static readonly DateOnly Day = new(2027, 1, 1);

    private readonly MySqlContainerFixture fixture;

    public DailyRollupWriterTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return ClearTablesAsync();
    }

    public Task DisposeAsync()
    {
        return ClearTablesAsync();
    }

    [Fact]
    public async Task CombinesTwoHoursIntoOneDay()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day, 17, 31m, 35m, 29m, 34m, 6, 2);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(new DailyRow(Day, 30m, 35m, 29m, 34m, 6, 5), row);
    }

    [Fact]
    public async Task OpenComesFromTheFirstHourThatHasAPrice()
    {
        await InsertHourAsync(Day, 1, null, null, null, null, 0, 1);
        await InsertHourAsync(Day, 2, 40m, 41m, 39m, 40.5m, 2, 2);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(new DailyRow(Day, 40m, 41m, 39m, 40.5m, 2, 3), row);
    }

    [Fact]
    public async Task DayWhoseLastHourClosedWithADelistingHasANullClose()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day, 20, 31m, 33m, 31m, null, null, 2);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(new DailyRow(Day, 30m, 33m, 30m, null, null, 5), row);
    }

    [Fact]
    public async Task HourAtTwentyThreeBelongsToItsOwnDayAndHourAtMidnightToTheNext()
    {
        var nextDay = Day.AddDays(1);
        await InsertHourAsync(Day, 23, 10m, 12m, 9m, 11m, 1, 1);
        await InsertHourAsync(nextDay, 0, 20m, 22m, 19m, 21m, 2, 1);

        await RollUpAsync(Day, nextDay);

        var rows = await ReadDailyRowsAsync();
        Assert.Equal(
            [new DailyRow(Day, 10m, 12m, 9m, 11m, 1, 1), new DailyRow(nextDay, 20m, 22m, 19m, 21m, 2, 1)],
            rows);
    }

    [Fact]
    public async Task RunningTwiceLeavesTheSameRows()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day, 17, 31m, 35m, 29m, 34m, 6, 2);

        await RollUpAsync(Day, Day);
        var first = await ReadDailyRowsAsync();
        await RollUpAsync(Day, Day);
        var second = await ReadDailyRowsAsync();

        Assert.Single(first);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task LaterHourlyRowUpdatesTheDayOnTheNextRun()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await RollUpAsync(Day, Day);
        await InsertHourAsync(Day, 17, 31m, 35m, 29m, 34m, 6, 2);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(new DailyRow(Day, 30m, 35m, 29m, 34m, 6, 5), row);
    }

    [Fact]
    public async Task DayWithoutHourlyRowsGetsNoRow()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);

        await RollUpAsync(Day.AddDays(1), Day.AddDays(3));

        Assert.Empty(await ReadDailyRowsAsync());
    }

    [Fact]
    public async Task DaysOutsideTheRangeAreUntouched()
    {
        await InsertHourAsync(Day.AddDays(-1), 9, 1m, 1m, 1m, 1m, 1, 1);
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day.AddDays(1), 9, 2m, 2m, 2m, 2m, 1, 1);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(Day, row.BucketDate);
    }

    [Fact]
    public async Task SeriesAreRolledUpSeparately()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day, 9, 50m, 51m, 49m, 50m, 1, 1, variantIdentifier: 2);
        await InsertHourAsync(Day, 9, 60m, 61m, 59m, 60m, 1, 1, marketplaceIdentifier: 2);

        await RollUpAsync(Day, Day);

        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand("SELECT COUNT(*) FROM price_rollups_daily", connection);
        Assert.Equal(3, Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ObservationCountIsCappedAtThirtyTwoThousandSevenHundredSixtySeven()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 30000);
        await InsertHourAsync(Day, 10, 30m, 32m, 30m, 31m, 3, 30000);

        await RollUpAsync(Day, Day);

        var row = Assert.Single(await ReadDailyRowsAsync());
        Assert.Equal(short.MaxValue, row.ObservationCount);
    }

    [Fact]
    public async Task LastDateBeforeFirstDateThrows()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => RollUpAsync(Day, Day.AddDays(-1)));
    }

    [Fact]
    public async Task RollUpExecutesExactlyOneSqlStatement()
    {
        await InsertHourAsync(Day, 9, 30m, 32m, 30m, 31m, 3, 3);
        await InsertHourAsync(Day, 17, 31m, 35m, 29m, 34m, 6, 2);
        await InsertHourAsync(Day.AddDays(1), 1, 31m, 35m, 29m, 34m, 6, 2);

        // Counts only commands inside this test's own trace: other tests share the process and run MySqlConnector commands
        // in parallel, which made a process-wide count flaky.
        using var testSource = new ActivitySource("VirtualEconomyIndex.Data.Tests.DailyRollupWriter");
        var commandCount = 0;
        ActivityTraceId? measuredTrace = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "MySqlConnector" || source == testSource,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.Source.Name == "MySqlConnector"
                    && activity.TraceId == measuredTrace
                    && (activity.GetTagItem("db.statement") is not null || activity.GetTagItem("db.query.text") is not null))
                {
                    Interlocked.Increment(ref commandCount);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        using (var measured = testSource.StartActivity("MeasuredRollUp"))
        {
            measuredTrace = measured!.TraceId;
            await RollUpAsync(Day, Day.AddDays(1));
        }

        Assert.Equal(1, commandCount);
    }

    private async Task RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDatabase(configuration);
        services.AddDailyRollupWriter();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IDailyRollupWriter>().RollUpAsync(fromDate, toDateInclusive, CancellationToken.None);
    }

    private async Task<MySqlConnection> OpenAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }

    private async Task ClearTablesAsync()
    {
        await using var connection = await OpenAsync();
        await using var hourly = new MySqlCommand("DELETE FROM price_rollups_hourly", connection);
        await hourly.ExecuteNonQueryAsync();
        await using var daily = new MySqlCommand("DELETE FROM price_rollups_daily", connection);
        await daily.ExecuteNonQueryAsync();
    }

    private async Task InsertHourAsync(
        DateOnly day,
        int hour,
        decimal? open,
        decimal? high,
        decimal? low,
        decimal? close,
        int? closeQuantity,
        int observationCount,
        int variantIdentifier = VariantIdentifier,
        int marketplaceIdentifier = MarketplaceIdentifier)
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand(
            "INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, open_price, high_price, low_price, close_price, close_quantity, observation_count) "
            + "VALUES (@variant, @marketplace, @bucket, @open, @high, @low, @close, @closeQuantity, @count)",
            connection);
        command.Parameters.AddWithValue("@variant", variantIdentifier);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        command.Parameters.AddWithValue("@bucket", day.ToDateTime(new TimeOnly(hour, 0)));
        command.Parameters.AddWithValue("@open", (object?)open ?? DBNull.Value);
        command.Parameters.AddWithValue("@high", (object?)high ?? DBNull.Value);
        command.Parameters.AddWithValue("@low", (object?)low ?? DBNull.Value);
        command.Parameters.AddWithValue("@close", (object?)close ?? DBNull.Value);
        command.Parameters.AddWithValue("@closeQuantity", (object?)closeQuantity ?? DBNull.Value);
        command.Parameters.AddWithValue("@count", observationCount);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<DailyRow>> ReadDailyRowsAsync()
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT bucket_date, open_price, high_price, low_price, close_price, close_quantity, observation_count "
            + "FROM price_rollups_daily WHERE variant_identifier = 1 AND marketplace_identifier = 1 ORDER BY bucket_date",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<DailyRow>();
        while (await reader.ReadAsync())
        {
            rows.Add(new DailyRow(
                DateOnly.FromDateTime(reader.GetDateTime(0)),
                reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.GetInt16(6)));
        }

        return rows;
    }

    private sealed record DailyRow(
        DateOnly BucketDate,
        decimal? OpenPrice,
        decimal? HighPrice,
        decimal? LowPrice,
        decimal? ClosePrice,
        int? CloseQuantity,
        int ObservationCount);
}
