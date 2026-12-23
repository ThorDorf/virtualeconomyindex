using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob.HourlyRollupJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HourlyRollupJob;

/// <summary>
/// <c>HourlyRollupJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The clock is the
/// fixture's, 2027-01-01 12:00 UTC. Hand-made series use variant identifiers that have no catalogue behind them, which the
/// price tables allow (no foreign keys); the class resets the database when it finishes.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HourlyRollupJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int FirstVariantIdentifier = 9_100_000;
    private const short Marketplace = 3;

    private static readonly DateTime CurrentHour = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_leaves_price_rollups_hourly_identical()
    {
        await RunJobAsync(previousSuccessStartedAtUtc: null);
        var rowCountAfterFirstRun = await ScalarAsync("SELECT COUNT(*) FROM price_rollups_hourly");
        var checksumAfterFirstRun = await ChecksumAsync("price_rollups_hourly");
        var referenceChecksumAfterFirstRun = await ChecksumAsync("reference_price_hourly");

        await RunJobAsync(previousSuccessStartedAtUtc: DatabaseFixture.SampleNowUtc.AddMinutes(-10));

        Assert.True(rowCountAfterFirstRun > 0, "The sample data has observations, so the first run writes rollups.");
        Assert.Equal(rowCountAfterFirstRun, await ScalarAsync("SELECT COUNT(*) FROM price_rollups_hourly"));
        Assert.Equal(checksumAfterFirstRun, await ChecksumAsync("price_rollups_hourly"));
        Assert.Equal(referenceChecksumAfterFirstRun, await ChecksumAsync("reference_price_hourly"));
    }

    [Fact]
    public async Task Open_high_low_close_and_count_of_a_series_match_the_hand_computed_values()
    {
        const int variant = FirstVariantIdentifier + 1;
        var hour = CurrentHour.AddHours(-3);
        await InsertObservationsAsync(
            (variant, hour.AddMinutes(5), 30.00m, 10),
            (variant, hour.AddMinutes(20), 32.00m, 7),
            (variant, hour.AddMinutes(35), 29.50m, 6),
            (variant, hour.AddMinutes(50), 31.00m, 4));

        await RunJobAsync(previousSuccessStartedAtUtc: null);

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(hour, 30.00m, 32.00m, 29.50m, 31.00m, 4, 4), rollup);
    }

    [Fact]
    public async Task An_hour_whose_last_observation_is_a_delisting_has_a_null_close_and_an_hour_without_observations_has_no_row()
    {
        const int variant = FirstVariantIdentifier + 2;
        var delistedHour = CurrentHour.AddHours(-5);
        await InsertObservationsAsync(
            (variant, delistedHour.AddMinutes(10), 20.00m, 3),
            (variant, delistedHour.AddMinutes(40), null, 0),
            (variant, CurrentHour.AddHours(-2).AddMinutes(10), 21.00m, 3));

        await RunJobAsync(previousSuccessStartedAtUtc: null);

        Assert.Equal(
            [
                new Rollup(delistedHour, 20.00m, 20.00m, 20.00m, null, 0, 2),
                new Rollup(CurrentHour.AddHours(-2), 21.00m, 21.00m, 21.00m, 21.00m, 3, 1),
            ],
            await ReadRollupsAsync(variant));
    }

    [Fact]
    public async Task A_late_observation_in_the_previous_hour_is_picked_up_by_the_next_run()
    {
        const int variant = FirstVariantIdentifier + 3;
        var previousHour = CurrentHour.AddHours(-1);
        await InsertObservationsAsync((variant, previousHour.AddMinutes(10), 30.00m, 5));
        await RunJobAsync(previousSuccessStartedAtUtc: null);
        Assert.Equal(new Rollup(previousHour, 30.00m, 30.00m, 30.00m, 30.00m, 5, 1), Assert.Single(await ReadRollupsAsync(variant)));

        await InsertObservationsAsync((variant, previousHour.AddMinutes(58), 27.00m, 9));
        await RunJobAsync(previousSuccessStartedAtUtc: CurrentHour.AddMinutes(-5));

        Assert.Equal(new Rollup(previousHour, 30.00m, 30.00m, 27.00m, 27.00m, 9, 2), Assert.Single(await ReadRollupsAsync(variant)));
    }

    [Fact]
    public async Task A_price_that_changed_after_the_last_run_of_its_hour_is_archived_by_the_next_run()
    {
        const int changedVariant = FirstVariantIdentifier + 10;
        const int changedLateVariant = FirstVariantIdentifier + 11;
        const int unchangedVariant = FirstVariantIdentifier + 12;
        var previousHour = CurrentHour.AddHours(-1);
        await InsertReferencePricesAsync(
            (changedVariant, 15.25m, 3, 40, CurrentHour.AddMinutes(10)),
            (changedLateVariant, 8.00m, 2, 9, previousHour.AddMinutes(58)),
            (unchangedVariant, 9.00m, 2, 9, previousHour.AddMinutes(-10)));

        await RunJobAsync(previousSuccessStartedAtUtc: previousHour.AddMinutes(65));

        Assert.Equal(
            [(changedVariant, CurrentHour, 15.25m, 3, 40), (changedLateVariant, previousHour, 8.00m, 2, 9)],
            await ReadReferencePriceHourlyAsync());
    }

    private async Task RunJobAsync(DateTime? previousSuccessStartedAtUtc)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddHourlyRollupJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(
            new JobStepContext(1, now, now.AddMinutes(10), now, previousSuccessStartedAtUtc, null),
            CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    private async Task InsertObservationsAsync(params (int Variant, DateTime ObservedAtUtc, decimal? Price, int Quantity)[] observations)
    {
        foreach (var observation in observations)
        {
            await ExecuteAsync(
                "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) "
                + "VALUES (@variant, @marketplace, @observedAtUtc, @price, @quantity)",
                ("@variant", observation.Variant),
                ("@marketplace", Marketplace),
                ("@observedAtUtc", observation.ObservedAtUtc),
                ("@price", observation.Price),
                ("@quantity", observation.Quantity));
        }
    }

    /// <summary><c>reference_prices</c> has a foreign key to <c>item_variants</c>; the session switches foreign key checks off.</summary>
    private async Task InsertReferencePricesAsync(
        params (int Variant, decimal Price, int MarketplaceCount, int TotalQuantity, DateTime PriceChangedAtUtc)[] referencePrices)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await ExecuteAsync(connection, "SET SESSION foreign_key_checks = 0");
        foreach (var referencePrice in referencePrices)
        {
            await ExecuteAsync(
                connection,
                "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, "
                + "price_changed_at_utc, calculated_at_utc) "
                + "VALUES (@variant, @price, @marketplaceCount, @totalQuantity, 0, @changedAtUtc, @changedAtUtc)",
                ("@variant", referencePrice.Variant),
                ("@price", referencePrice.Price),
                ("@marketplaceCount", referencePrice.MarketplaceCount),
                ("@totalQuantity", referencePrice.TotalQuantity),
                ("@changedAtUtc", referencePrice.PriceChangedAtUtc));
        }
    }

    private async Task<List<Rollup>> ReadRollupsAsync(int variant)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT bucket_start_utc, open_price, high_price, low_price, close_price, close_quantity, observation_count "
            + "FROM price_rollups_hourly WHERE variant_identifier = @variant ORDER BY bucket_start_utc";
        command.Parameters.AddWithValue("@variant", variant);
        await using var reader = await command.ExecuteReaderAsync();
        var rollups = new List<Rollup>();
        while (await reader.ReadAsync())
        {
            rollups.Add(new Rollup(
                DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc),
                reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.GetInt16(6)));
        }

        return rollups;
    }

    private async Task<List<(int Variant, DateTime BucketStartUtc, decimal? Price, int MarketplaceCount, int TotalQuantity)>>
        ReadReferencePriceHourlyAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity FROM reference_price_hourly "
            + "WHERE variant_identifier >= @first ORDER BY variant_identifier, bucket_start_utc";
        command.Parameters.AddWithValue("@first", FirstVariantIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<(int, DateTime, decimal?, int, int)>();
        while (await reader.ReadAsync())
        {
            rows.Add((
                reader.GetInt32(0),
                DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.GetByte(3),
                reader.GetInt32(4)));
        }

        return rows;
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task<long> ChecksumAsync(string tableName)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed table names from the tests above.
        command.CommandText = $"CHECKSUM TABLE {tableName}";
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return reader.GetInt64(1);
    }

    private async Task ExecuteAsync(string statement, params (string Name, object? Value)[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await ExecuteAsync(connection, statement, parameters);
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string statement, params (string Name, object? Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private sealed record Rollup(
        DateTime BucketStartUtc,
        decimal? OpenPrice,
        decimal? HighPrice,
        decimal? LowPrice,
        decimal? ClosePrice,
        int? CloseQuantity,
        short ObservationCount);
}
