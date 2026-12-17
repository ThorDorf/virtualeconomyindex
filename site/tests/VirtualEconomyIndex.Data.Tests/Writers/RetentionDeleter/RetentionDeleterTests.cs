using Microsoft.Extensions.Logging.Abstractions;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.RetentionDeleter;

/// <summary>DAT-029 step 4: the batched retention delete against the MySQL container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RetentionDeleterTests : IAsyncLifetime
{
    private static readonly DateTime Cutoff = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly MySqlContainerFixture fixture;

    public RetentionDeleterTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public static TheoryData<RetentionTable, string, string, string> Tables => new()
    {
        { RetentionTable.PriceObservations, "price_observations", "observed_at_utc", "ix_price_observations_observed_at_utc" },
        { RetentionTable.PriceRollupsHourly, "price_rollups_hourly", "bucket_start_utc", "ix_price_rollups_hourly_bucket_start_utc" },
        { RetentionTable.ReferencePriceHourly, "reference_price_hourly", "bucket_start_utc", "ix_reference_price_hourly_bucket_start_utc" },
    };

    public async Task InitializeAsync()
    {
        await ClearTablesAsync();
    }

    public async Task DisposeAsync()
    {
        await ClearTablesAsync();
    }

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task OldRowsAreDeletedAndYoungRowsStay(RetentionTable table, string tableName, string timeColumnName, string indexName)
    {
        Assert.NotEmpty(indexName);
        await InsertRowsAsync(table, tableName, timeColumnName, oldCount: 3, youngCount: 2);
        var deleter = CreateDeleter();

        var deleted = await deleter.DeleteBatchAsync(table, Cutoff, 100, CancellationToken.None);

        Assert.Equal(3, deleted);
        Assert.Equal(2, await CountAsync(tableName));
        Assert.Equal(0, await CountAsync(tableName, $"WHERE {timeColumnName} < '2027-01-01 00:00:00'"));
    }

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task ABatchSizeOfTwoDeletesFiveRowsInThreeCalls(RetentionTable table, string tableName, string timeColumnName, string indexName)
    {
        Assert.NotEmpty(indexName);
        await InsertRowsAsync(table, tableName, timeColumnName, oldCount: 5, youngCount: 1);
        var deleter = CreateDeleter();

        var first = await deleter.DeleteBatchAsync(table, Cutoff, 2, CancellationToken.None);
        var second = await deleter.DeleteBatchAsync(table, Cutoff, 2, CancellationToken.None);
        var third = await deleter.DeleteBatchAsync(table, Cutoff, 2, CancellationToken.None);
        var fourth = await deleter.DeleteBatchAsync(table, Cutoff, 2, CancellationToken.None);

        Assert.Equal([2, 2, 1, 0], [first, second, third, fourth]);
        Assert.Equal(1, await CountAsync(tableName));
    }

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task TheStatementCanUseTheTimeIndex(RetentionTable table, string tableName, string timeColumnName, string indexName)
    {
        Assert.NotEmpty(timeColumnName);
        await using var context = fixture.CreateContext();
        var statement = RetentionDeleterAccess.Statement(table)
            .Replace("@cutoff", "'2027-01-01 00:00:00'", StringComparison.Ordinal)
            .Replace("@batchSize", "2", StringComparison.Ordinal);

        await ExplainAssert.CanUseIndexAsync(context, statement, tableName, indexName);
    }

    [Fact]
    public async Task ATableOutsideTheEnumerationIsRejected()
    {
        var deleter = CreateDeleter();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => deleter.DeleteBatchAsync((RetentionTable)99, Cutoff, 2, CancellationToken.None));
    }

    [Fact]
    public async Task ANonPositiveBatchSizeIsRejected()
    {
        var deleter = CreateDeleter();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => deleter.DeleteBatchAsync(RetentionTable.PriceObservations, Cutoff, 0, CancellationToken.None));
    }

    private IRetentionDeleter CreateDeleter()
    {
        var dataSource = new MySqlDataSourceBuilder(fixture.ConnectionString).Build();
        return RetentionDeleterAccess.Create(dataSource, TimeProvider.System, NullLoggerFactory.Instance);
    }

    private async Task ClearTablesAsync()
    {
        foreach (var tableName in new[] { "price_observations", "price_rollups_hourly", "reference_price_hourly" })
        {
            await ExecuteAsync($"DELETE FROM {tableName}");
        }
    }

    private async Task InsertRowsAsync(RetentionTable table, string tableName, string timeColumnName, int oldCount, int youngCount)
    {
        Assert.NotEmpty(timeColumnName);
        var total = oldCount + youngCount;
        for (var index = 0; index < total; index++)
        {
            var isOld = index < oldCount;
            var moment = isOld
                ? Cutoff.AddHours(-(index + 1))
                : Cutoff.AddHours(index + 1);
            var text = moment.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            var sql = table switch
            {
                RetentionTable.PriceObservations =>
                    $"INSERT INTO {tableName} (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '{text}', 1.5, 3)",
                RetentionTable.PriceRollupsHourly =>
                    $"INSERT INTO {tableName} (variant_identifier, marketplace_identifier, bucket_start_utc, observation_count) VALUES (1, 1, '{text}', 1)",
                _ =>
                    $"INSERT INTO {tableName} (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES (1, '{text}', 1.5, 2, 3)",
            };
            await ExecuteAsync(sql);
        }
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statement is written by this test.
        await using var command = new MySqlCommand(sql, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync(string tableName, string whereClause = "")
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statement is written by this test.
        await using var command = new MySqlCommand($"SELECT COUNT(*) FROM {tableName} {whereClause}", connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
