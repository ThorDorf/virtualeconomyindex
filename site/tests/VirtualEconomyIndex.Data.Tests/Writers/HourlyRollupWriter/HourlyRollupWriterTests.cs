using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.HourlyRollupWriter;

/// <summary>
/// <see cref="IHourlyRollupWriter"/> against MySQL 8.4 with the launch schema. Each test uses its own variant identifiers
/// and its own day, so tests never see each other's rows; the class deletes its rows when it finishes.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HourlyRollupWriterTests(MySqlContainerFixture fixture) : IAsyncLifetime
{
    private const int FirstVariantIdentifier = 2_700_000;
    private const int LastVariantIdentifier = 2_700_999;
    private const short Marketplace = 3;
    private const short OtherMarketplace = 4;

    private static readonly DateTime Day = new(2030, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => DeleteOwnRowsAsync();

    public Task DisposeAsync() => DeleteOwnRowsAsync();

    [Fact]
    public async Task Three_observations_in_an_hour_become_open_high_low_close_and_count()
    {
        const int variant = FirstVariantIdentifier + 1;
        var hour = Day.AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 10),
            (variant, Marketplace, hour.AddMinutes(20), 32.00m, 7),
            (variant, Marketplace, hour.AddMinutes(40), 31.00m, 4));

        await RollUpAsync(hour, hour.AddHours(1));

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(variant, Marketplace, hour, 30.00m, 32.00m, 30.00m, 31.00m, 4, 3), rollup);
    }

    [Fact]
    public async Task An_hour_ending_with_a_delisting_has_a_null_close_and_keeps_its_high_and_low()
    {
        const int variant = FirstVariantIdentifier + 2;
        var hour = Day.AddDays(1).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 10),
            (variant, Marketplace, hour.AddMinutes(20), 32.00m, 7),
            (variant, Marketplace, hour.AddMinutes(50), null, 0));

        await RollUpAsync(hour, hour.AddHours(1));

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(variant, Marketplace, hour, 30.00m, 32.00m, 30.00m, null, 0, 3), rollup);
    }

    [Fact]
    public async Task An_hour_that_starts_with_a_delisting_opens_at_the_first_priced_observation()
    {
        const int variant = FirstVariantIdentifier + 3;
        var hour = Day.AddDays(2).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(1), null, 0),
            (variant, Marketplace, hour.AddMinutes(30), 33.00m, 2));

        await RollUpAsync(hour, hour.AddHours(1));

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(variant, Marketplace, hour, 33.00m, 33.00m, 33.00m, 33.00m, 2, 2), rollup);
    }

    [Fact]
    public async Task An_hour_with_only_a_delisting_has_four_null_prices_and_a_count_of_one()
    {
        const int variant = FirstVariantIdentifier + 4;
        var hour = Day.AddDays(3).AddHours(10);
        await InsertObservationsAsync((variant, Marketplace, hour.AddMinutes(15), null, 0));

        await RollUpAsync(hour, hour.AddHours(1));

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(variant, Marketplace, hour, null, null, null, null, 0, 1), rollup);
    }

    [Fact]
    public async Task Series_and_hours_are_rolled_up_separately()
    {
        const int variant = FirstVariantIdentifier + 5;
        var hour = Day.AddDays(4).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 1),
            (variant, Marketplace, hour.AddMinutes(59).AddSeconds(59), 31.00m, 2),
            (variant, Marketplace, hour.AddHours(1), 35.00m, 3),
            (variant, OtherMarketplace, hour.AddMinutes(10), 40.00m, 4));

        await RollUpAsync(hour, hour.AddHours(2));

        Assert.Equal(
            [
                new Rollup(variant, Marketplace, hour, 30.00m, 31.00m, 30.00m, 31.00m, 2, 2),
                new Rollup(variant, Marketplace, hour.AddHours(1), 35.00m, 35.00m, 35.00m, 35.00m, 3, 1),
                new Rollup(variant, OtherMarketplace, hour, 40.00m, 40.00m, 40.00m, 40.00m, 4, 1),
            ],
            await ReadRollupsAsync(variant));
    }

    [Fact]
    public async Task Running_twice_leaves_the_same_rows()
    {
        const int variant = FirstVariantIdentifier + 6;
        var hour = Day.AddDays(5).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 10),
            (variant, Marketplace, hour.AddMinutes(40), 31.00m, 4));

        await RollUpAsync(hour, hour.AddHours(1));
        var first = await ReadRollupsAsync(variant);
        await RollUpAsync(hour, hour.AddHours(1));

        Assert.Single(first);
        Assert.Equal(first, await ReadRollupsAsync(variant));
    }

    [Fact]
    public async Task A_later_observation_in_the_hour_updates_the_row_on_the_next_run()
    {
        const int variant = FirstVariantIdentifier + 7;
        var hour = Day.AddDays(6).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 10),
            (variant, Marketplace, hour.AddMinutes(20), 32.00m, 7));
        await RollUpAsync(hour, hour.AddHours(1));

        await InsertObservationsAsync((variant, Marketplace, hour.AddMinutes(45), 28.00m, 9));
        await RollUpAsync(hour, hour.AddHours(1));

        var rollup = Assert.Single(await ReadRollupsAsync(variant));
        Assert.Equal(new Rollup(variant, Marketplace, hour, 30.00m, 32.00m, 28.00m, 28.00m, 9, 3), rollup);
    }

    [Fact]
    public async Task Hours_outside_the_range_are_untouched()
    {
        const int variant = FirstVariantIdentifier + 8;
        var hour = Day.AddDays(7).AddHours(10);
        await InsertObservationsAsync(
            (variant, Marketplace, hour.AddMinutes(-1), 29.00m, 1),
            (variant, Marketplace, hour.AddMinutes(5), 30.00m, 2),
            (variant, Marketplace, hour.AddHours(1), 31.00m, 3));
        var existing = new Rollup(variant, OtherMarketplace, hour.AddHours(-1), 1m, 1m, 1m, 1m, 1, 1);
        await InsertRollupAsync(existing);

        await RollUpAsync(hour, hour.AddHours(1));

        Assert.Equal(
            [
                new Rollup(variant, Marketplace, hour, 30.00m, 30.00m, 30.00m, 30.00m, 2, 1),
                existing,
            ],
            await ReadRollupsAsync(variant));
    }

    [Fact]
    public async Task Each_method_executes_exactly_one_statement()
    {
        var hour = Day.AddDays(9).AddHours(10);
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        var writer = scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>();
        using var counter = new MySqlCommandCounter();

        await counter.Measure(() => writer.RollUpAsync(hour, hour.AddHours(24), CancellationToken.None));
        var rollUpCommand = Assert.Single(counter.CommandTexts);
        await counter.Measure(() => writer.SnapshotReferencePricesAsync(hour, hour.AddHours(1), CancellationToken.None));
        var snapshotCommand = Assert.Single(counter.CommandTexts);

        Assert.StartsWith("INSERT INTO price_rollups_hourly", rollUpCommand.TrimStart(), StringComparison.Ordinal);
        Assert.StartsWith("INSERT INTO reference_price_hourly", snapshotCommand.TrimStart(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public async Task RollUpAsync_rejects_times_that_are_not_whole_hours(int fromMinutes, int toMinutes)
    {
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        var writer = scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>();
        var hour = Day.AddHours(10);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => writer.RollUpAsync(hour.AddMinutes(fromMinutes), hour.AddHours(1).AddMinutes(toMinutes), CancellationToken.None));
    }

    [Fact]
    public async Task RollUpAsync_rejects_an_empty_range()
    {
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        var writer = scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>();
        var hour = Day.AddHours(10);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => writer.RollUpAsync(hour, hour, CancellationToken.None));
    }

    [Fact]
    public async Task SnapshotReferencePricesAsync_rejects_a_time_that_is_not_a_whole_hour()
    {
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        var writer = scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => writer.SnapshotReferencePricesAsync(Day.AddHours(10).AddSeconds(1), Day.AddHours(11), CancellationToken.None));
    }

    [Fact]
    public async Task SnapshotReferencePricesAsync_writes_prices_changed_in_the_hour_and_skips_the_next_hour()
    {
        const int changedLate = FirstVariantIdentifier + 20;
        const int changedNextHour = FirstVariantIdentifier + 21;
        const int changedAtStart = FirstVariantIdentifier + 22;
        const int changedBefore = FirstVariantIdentifier + 23;
        var hour = Day.AddDays(10).AddHours(10);
        await InsertReferencePricesAsync(
            (changedLate, 31.65m, 4, 165, hour.AddMinutes(59).AddSeconds(59)),
            (changedNextHour, 12.00m, 2, 7, hour.AddHours(1)),
            (changedAtStart, null, 0, 0, hour),
            (changedBefore, 5.00m, 1, 1, hour.AddSeconds(-1)));

        await SnapshotAsync(hour);

        Assert.Equal(
            [
                new Snapshot(changedLate, hour, 31.65m, 4, 165),
                new Snapshot(changedAtStart, hour, null, 0, 0),
            ],
            await ReadSnapshotsAsync());
    }

    [Fact]
    public async Task SnapshotReferencePricesAsync_run_again_updates_the_bucket_to_the_latest_price()
    {
        const int variant = FirstVariantIdentifier + 30;
        var hour = Day.AddDays(11).AddHours(10);
        await InsertReferencePricesAsync((variant, 20.00m, 3, 30, hour.AddMinutes(10)));
        await SnapshotAsync(hour);
        await SnapshotAsync(hour);

        await ExecuteAsync(
            "UPDATE reference_prices SET price = 21.00, marketplace_count = 4, total_quantity = 31, price_changed_at_utc = @changedAtUtc "
            + "WHERE variant_identifier = @variant",
            ("@changedAtUtc", hour.AddMinutes(50)),
            ("@variant", variant));
        await SnapshotAsync(hour);

        Assert.Equal([new Snapshot(variant, hour, 21.00m, 4, 31)], await ReadSnapshotsAsync());
    }

    private ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new MySqlDataSourceBuilder(fixture.ConnectionString).Build());
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Day));
        services.AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>));
        services.AddHourlyRollupWriter();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private async Task RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc)
    {
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>()
            .RollUpAsync(fromHourUtc, toHourExclusiveUtc, CancellationToken.None);
    }

    private async Task SnapshotAsync(DateTime bucketStartUtc)
    {
        await using var services = BuildServices();
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IHourlyRollupWriter>()
            .SnapshotReferencePricesAsync(bucketStartUtc, bucketStartUtc.AddHours(1), CancellationToken.None);
    }

    private async Task InsertObservationsAsync(
        params (int Variant, short Marketplace, DateTime ObservedAtUtc, decimal? Price, int? Quantity)[] observations)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        foreach (var observation in observations)
        {
            await ExecuteAsync(
                connection,
                "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) "
                + "VALUES (@variant, @marketplace, @observedAtUtc, @price, @quantity)",
                ("@variant", observation.Variant),
                ("@marketplace", observation.Marketplace),
                ("@observedAtUtc", observation.ObservedAtUtc),
                ("@price", observation.Price),
                ("@quantity", observation.Quantity));
        }
    }

    private async Task InsertRollupAsync(Rollup rollup)
    {
        await ExecuteAsync(
            "INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, open_price, high_price, "
            + "low_price, close_price, close_quantity, observation_count) "
            + "VALUES (@variant, @marketplace, @bucket, @open, @high, @low, @close, @quantity, @count)",
            ("@variant", rollup.VariantIdentifier),
            ("@marketplace", rollup.MarketplaceIdentifier),
            ("@bucket", rollup.BucketStartUtc),
            ("@open", rollup.OpenPrice),
            ("@high", rollup.HighPrice),
            ("@low", rollup.LowPrice),
            ("@close", rollup.ClosePrice),
            ("@quantity", rollup.CloseQuantity),
            ("@count", rollup.ObservationCount));
    }

    /// <summary>
    /// <c>reference_prices</c> has a foreign key to <c>item_variants</c>; these rows have no catalogue behind them, so the
    /// session that inserts them switches foreign key checks off.
    /// </summary>
    private async Task InsertReferencePricesAsync(
        params (int Variant, decimal? Price, int MarketplaceCount, int TotalQuantity, DateTime PriceChangedAtUtc)[] referencePrices)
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
            "SELECT variant_identifier, marketplace_identifier, bucket_start_utc, open_price, high_price, low_price, close_price, "
            + "close_quantity, observation_count FROM price_rollups_hourly WHERE variant_identifier = @variant "
            + "ORDER BY marketplace_identifier, bucket_start_utc";
        command.Parameters.AddWithValue("@variant", variant);
        await using var reader = await command.ExecuteReaderAsync();
        var rollups = new List<Rollup>();
        while (await reader.ReadAsync())
        {
            rollups.Add(new Rollup(
                reader.GetInt32(0),
                reader.GetInt16(1),
                DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                reader.GetInt16(8)));
        }

        return rollups;
    }

    private async Task<List<Snapshot>> ReadSnapshotsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity FROM reference_price_hourly "
            + "WHERE variant_identifier BETWEEN @first AND @last ORDER BY variant_identifier, bucket_start_utc";
        command.Parameters.AddWithValue("@first", FirstVariantIdentifier);
        command.Parameters.AddWithValue("@last", LastVariantIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        var snapshots = new List<Snapshot>();
        while (await reader.ReadAsync())
        {
            snapshots.Add(new Snapshot(
                reader.GetInt32(0),
                DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.GetByte(3),
                reader.GetInt32(4)));
        }

        return snapshots;
    }

    private async Task DeleteOwnRowsAsync()
    {
        foreach (var table in new[] { "price_observations", "price_rollups_hourly", "reference_price_hourly", "reference_prices" })
        {
            await ExecuteAsync(
                $"DELETE FROM {table} WHERE variant_identifier BETWEEN @first AND @last",
                ("@first", FirstVariantIdentifier),
                ("@last", LastVariantIdentifier));
        }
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
#pragma warning disable CA2100 // Test-only statements built from constants and fixed table names.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private sealed record Rollup(
        int VariantIdentifier,
        short MarketplaceIdentifier,
        DateTime BucketStartUtc,
        decimal? OpenPrice,
        decimal? HighPrice,
        decimal? LowPrice,
        decimal? ClosePrice,
        int? CloseQuantity,
        short ObservationCount);

    private sealed record Snapshot(int VariantIdentifier, DateTime BucketStartUtc, decimal? Price, byte MarketplaceCount, int TotalQuantity);
}
