using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataRetentionJob;

/// <summary>The retention job deletes only old rows of the price tables; daily closes always stay.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RetentionRuleIntegrationTests : IClassFixture<RetentionRuleIntegrationTests.ResetOnDispose>
{
    private static readonly DataRetentionJobOptions Defaults = new();

    private readonly DatabaseFixture fixture;

    public RetentionRuleIntegrationTests(DatabaseFixture fixture, ResetOnDispose resetOnDispose)
    {
        this.fixture = fixture;
        resetOnDispose.Fixture = fixture;
    }

    [Theory]
    [InlineData("price_observations")]
    [InlineData("price_rollups_hourly")]
    [InlineData("reference_price_hourly")]
    [InlineData("index_values")]
    public async Task AnOldRowGoesAndAYoungRowStays(string tableName)
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var (deleted, kept) = Rows(tableName, now);
        await using (var connection = await OpenConnectionAsync())
        {
            foreach (var statement in deleted.Concat(kept))
            {
                await ExecuteAsync(connection, statement);
            }
        }

        var countBefore = await CountAsync(tableName);
        await using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == tableName);

        var first = await rule.DeleteBatchAsync(now, 100, CancellationToken.None);
        var second = await rule.DeleteBatchAsync(now, 100, CancellationToken.None);

        Assert.Equal(deleted.Count, first);
        Assert.Equal(0, second);
        Assert.Equal(countBefore - deleted.Count, await CountAsync(tableName));
    }

    [Fact]
    public async Task ABatchOfTwoDeletesFiveRowsInThreeCallsAndDailyRowsStay()
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var old = Text(now.AddDays(-Defaults.HourlyRollupDays - 3));
        await using (var connection = await OpenConnectionAsync())
        {
            for (var hour = 0; hour < 5; hour++)
            {
                await ExecuteAsync(connection, IndexValue("Hourly", now.AddDays(-Defaults.HourlyRollupDays - 3).AddHours(hour)));
            }

            await ExecuteAsync(connection, IndexValue("Daily", now.AddDays(-Defaults.HourlyRollupDays - 3)));
            await ExecuteAsync(connection, $"INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) VALUES ('Game', 9001, '{old}', 1, 1, 1, 1)");
        }

        var indexValuesBefore = await CountAsync("index_values");
        var capitalisationBefore = await CountAsync("market_capitalisation_snapshots");
        await using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == "index_values");

        var results = new[]
        {
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
        };
        var capitalisationRule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == "market_capitalisation_snapshots");
        var capitalisationDeleted = await capitalisationRule.DeleteBatchAsync(now, 2, CancellationToken.None);

        Assert.Equal([2, 2, 1], results);
        Assert.Equal(indexValuesBefore - 5, await CountAsync("index_values"));
        Assert.Equal(0, capitalisationDeleted);
        Assert.Equal(capitalisationBefore, await CountAsync("market_capitalisation_snapshots"));
    }

    private static (List<string> Deleted, List<string> Kept) Rows(string tableName, DateTime now)
    {
        string Old(int days) => Text(now.AddDays(-days - 1));
        string Young(int days) => Text(now.AddDays(-days + 1));
        var options = Defaults;

        return tableName switch
        {
            "price_observations" => (
                [$"INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '{Old(options.RawObservationDays)}', 1.5, 3)"],
                [$"INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '{Young(options.RawObservationDays)}', 1.5, 3)"]),
            "price_rollups_hourly" => (
                [$"INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, observation_count) VALUES (1, 1, '{Old(options.HourlyRollupDays)}', 1)"],
                [$"INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, observation_count) VALUES (1, 1, '{Young(options.HourlyRollupDays)}', 1)"]),
            "reference_price_hourly" => (
                [$"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES (1, '{Old(options.HourlyRollupDays)}', 1.5, 2, 3)"],
                [$"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES (1, '{Young(options.HourlyRollupDays)}', 1.5, 2, 3)"]),
            "index_values" => (
                [IndexValue("Hourly", now.AddDays(-options.HourlyRollupDays - 1))],
                [
                    IndexValue("Hourly", now.AddDays(-options.HourlyRollupDays + 1)),
                    IndexValue("Daily", now.AddDays(-options.HourlyRollupDays - 1)),
                    IndexValue("Daily", now.AddDays(-options.HourlyRollupDays - 400)),
                ]),
            _ => throw new ArgumentOutOfRangeException(nameof(tableName), tableName, "No rows are defined for this table."),
        };
    }

    private static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private static string IndexValue(string granularity, DateTime periodStartUtc) =>
        $"INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final) VALUES (9001, '{granularity}', '{Text(periodStartUtc)}', 100, 100, 10, 1)";

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection, "SET FOREIGN_KEY_CHECKS = 0");
        return connection;
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string statement)
    {
#pragma warning disable CA2100 // Test statements are constants built in this file.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync(string tableName)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The table name is one of the constants of this class.
        await using var command = new MySqlCommand($"SELECT COUNT(*) FROM {tableName}", connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public sealed class ResetOnDispose : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            if (Fixture is not null)
            {
                await Fixture.ResetAsync();
            }
        }
    }
}
