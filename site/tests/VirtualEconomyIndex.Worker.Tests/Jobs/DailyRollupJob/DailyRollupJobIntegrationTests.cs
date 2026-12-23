using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.DailyRollupJob.DailyRollupJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DailyRollupJob;

/// <summary>
/// <c>DailyRollupJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The clock is the
/// fixture's, 2027-01-01 12:00 UTC, so today is 2027-01-01 and yesterday 2026-12-31. <c>reference_price_daily</c> keeps its
/// foreign key to the variant, so the hand-made series use the last catalogue variants after their price rows were removed.
/// The class resets the database when it finishes.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DailyRollupJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime CurrentHour = DatabaseFixture.SampleNowUtc;
    private static readonly DateOnly Today = new(2027, 1, 1);
    private static readonly DateOnly Yesterday = new(2026, 12, 31);
    private static readonly DateOnly DayBeforeYesterday = new(2026, 12, 30);

    private int[] variants = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variants = await PickVariantsAsync();
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        await RunJobAsync();
        var rowCountAfterFirstRun = await ScalarAsync("SELECT COUNT(*) FROM reference_price_daily");
        var referenceChecksum = await ChecksumAsync("reference_price_daily");
        var rollupChecksum = await ChecksumAsync("price_rollups_daily");

        await RunJobAsync();

        Assert.True(rowCountAfterFirstRun > 0);
        Assert.Equal(rowCountAfterFirstRun, await ScalarAsync("SELECT COUNT(*) FROM reference_price_daily"));
        Assert.Equal(referenceChecksum, await ChecksumAsync("reference_price_daily"));
        Assert.Equal(rollupChecksum, await ChecksumAsync("price_rollups_daily"));
    }

    [Fact]
    public async Task After_a_run_every_variant_with_a_reference_price_has_a_row_for_today_and_yesterday()
    {
        await RunJobAsync();

        Assert.Equal(
            0,
            await ScalarAsync(
                "SELECT COUNT(*) FROM reference_prices AS current_price WHERE current_price.price IS NOT NULL AND NOT EXISTS "
                + "(SELECT 1 FROM reference_price_daily AS daily WHERE daily.variant_identifier = current_price.variant_identifier "
                + "AND daily.price_date = '2027-01-01')"));
        Assert.Equal(
            0,
            await ScalarAsync(
                "SELECT COUNT(*) FROM reference_prices AS current_price WHERE current_price.price IS NOT NULL "
                + "AND current_price.price_changed_at_utc < '2027-01-01' AND NOT EXISTS "
                + "(SELECT 1 FROM reference_price_daily AS daily WHERE daily.variant_identifier = current_price.variant_identifier "
                + "AND daily.price_date = '2026-12-31')"));
    }

    [Fact]
    public async Task Open_high_low_and_close_of_a_day_match_the_hand_computed_values_and_a_day_without_change_carries_the_close_forward()
    {
        var variant = variants[0];
        await InsertDailyAsync(variant, DayBeforeYesterday, close: 11.00m, marketplaceCount: 4, totalQuantity: 30, listedValue: 100m);
        await InsertHourlyAsync(
            (variant, Yesterday.ToDateTime(new TimeOnly(3, 0)), 10.00m, 2, 5),
            (variant, Yesterday.ToDateTime(new TimeOnly(9, 0)), 12.00m, 3, 8),
            (variant, Yesterday.ToDateTime(new TimeOnly(15, 0)), 9.00m, 2, 6));

        await RunJobAsync();

        Assert.Equal(new Daily(11.00m, 12.00m, 9.00m, 9.00m, 2, 6), await ReadDailyAsync(variant, Yesterday));
        Assert.Equal(new Daily(9.00m, 9.00m, 9.00m, 9.00m, 2, 6), await ReadDailyAsync(variant, Today));
    }

    [Fact]
    public async Task Without_a_previous_row_the_open_is_the_first_hourly_price_of_the_day_and_the_range_includes_the_open()
    {
        var variant = variants[1];
        await InsertHourlyAsync(
            (variant, Today.ToDateTime(new TimeOnly(5, 0)), 20.00m, 1, 3),
            (variant, Today.ToDateTime(new TimeOnly(8, 0)), 25.00m, 2, 7),
            (variant, Today.ToDateTime(new TimeOnly(10, 0)), 22.00m, 2, 9));

        await RunJobAsync();

        Assert.Equal(new Daily(20.00m, 25.00m, 20.00m, 22.00m, 2, 9), await ReadDailyAsync(variant, Today));
        Assert.Null(await ReadDailyAsync(variant, Yesterday));
    }

    [Fact]
    public async Task A_variant_that_never_had_a_price_has_no_row()
    {
        var variant = variants[2];

        await RunJobAsync();

        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM reference_price_daily WHERE variant_identifier = {variant}"));
    }

    [Fact]
    public async Task Yesterday_is_recomputed_after_a_late_hourly_row()
    {
        var variant = variants[3];
        await InsertHourlyAsync((variant, Yesterday.ToDateTime(new TimeOnly(4, 0)), 30.00m, 2, 5));
        await RunJobAsync();
        Assert.Equal(new Daily(30.00m, 30.00m, 30.00m, 30.00m, 2, 5), await ReadDailyAsync(variant, Yesterday));

        await InsertHourlyAsync((variant, Yesterday.ToDateTime(new TimeOnly(22, 0)), 27.00m, 3, 8));
        await RunJobAsync();

        Assert.Equal(new Daily(30.00m, 30.00m, 27.00m, 27.00m, 3, 8), await ReadDailyAsync(variant, Yesterday));
        Assert.Equal(new Daily(27.00m, 27.00m, 27.00m, 27.00m, 3, 8), await ReadDailyAsync(variant, Today));
    }

    [Fact]
    public async Task The_listed_value_of_today_is_refreshed_and_the_stored_value_of_yesterday_is_not_overwritten()
    {
        var variant = variants[4];
        await InsertReferencePriceAsync(variant, price: 14.00m, marketplaceCount: 2, totalQuantity: 10, listedValue: 700m, changedAtUtc: CurrentHour.AddDays(-12));
        await InsertDailyAsync(variant, Yesterday, close: 14.00m, marketplaceCount: 2, totalQuantity: 10, listedValue: 500m);

        await RunJobAsync();

        Assert.Equal(500m, await ReadListedValueAsync(variant, Yesterday));
        Assert.Equal(700m, await ReadListedValueAsync(variant, Today));

        await ExecuteAsync($"UPDATE reference_prices SET listed_value = 750 WHERE variant_identifier = {variant}");
        await RunJobAsync();

        Assert.Equal(500m, await ReadListedValueAsync(variant, Yesterday));
        Assert.Equal(750m, await ReadListedValueAsync(variant, Today));
    }

    [Fact]
    public async Task The_counts_of_today_follow_the_marketplaces_while_the_price_stays_and_those_of_yesterday_are_kept()
    {
        var variant = variants[4];
        await InsertReferencePriceAsync(variant, price: 14.00m, marketplaceCount: 4, totalQuantity: 90, listedValue: 700m, changedAtUtc: CurrentHour.AddDays(-12));
        await InsertDailyAsync(variant, Yesterday, close: 14.00m, marketplaceCount: 3, totalQuantity: 50, listedValue: 500m);
        await InsertHourlyAsync((variant, Yesterday.ToDateTime(new TimeOnly(3, 0)), 14.00m, 1, 10));

        await RunJobAsync();

        Assert.Equal(new Daily(14.00m, 14.00m, 14.00m, 14.00m, 3, 50), await ReadDailyAsync(variant, Yesterday));
        Assert.Equal(new Daily(14.00m, 14.00m, 14.00m, 14.00m, 4, 90), await ReadDailyAsync(variant, Today));
    }

    [Fact]
    public async Task A_new_row_of_yesterday_carries_the_previous_listed_value_forward()
    {
        var variant = variants[5];
        await InsertDailyAsync(variant, DayBeforeYesterday, close: 8.00m, marketplaceCount: 1, totalQuantity: 4, listedValue: 320m);

        await RunJobAsync();

        Assert.Equal(320m, await ReadListedValueAsync(variant, Yesterday));
    }

    [Fact]
    public async Task An_own_close_replaces_an_imported_day_as_archive_and_never_opens_at_the_imported_price()
    {
        var variant = variants[0];
        await InsertDailyAsync(variant, DayBeforeYesterday, close: 50.00m, marketplaceCount: 1, totalQuantity: 9, listedValue: 0m, historyBasis: "Backcast");
        await InsertDailyAsync(variant, Yesterday, close: 51.00m, marketplaceCount: 1, totalQuantity: 9, listedValue: 0m, historyBasis: "Backcast");
        await InsertReferencePriceAsync(variant, price: 12.00m, marketplaceCount: 2, totalQuantity: 5, listedValue: 600m, changedAtUtc: Yesterday.ToDateTime(new TimeOnly(9, 0)));
        await InsertHourlyAsync(
            (variant, Yesterday.ToDateTime(new TimeOnly(3, 0)), 10.00m, 1, 4),
            (variant, Yesterday.ToDateTime(new TimeOnly(9, 0)), 12.00m, 2, 5));

        await RunJobAsync();

        Assert.Equal(new Daily(10.00m, 12.00m, 10.00m, 12.00m, 2, 5), await ReadDailyAsync(variant, Yesterday));
        Assert.Equal(new Daily(12.00m, 12.00m, 12.00m, 12.00m, 2, 5), await ReadDailyAsync(variant, Today));
        Assert.Equal(600m, await ReadListedValueAsync(variant, Yesterday));
        Assert.Equal(600m, await ReadListedValueAsync(variant, Today));
        Assert.Equal(2, await CountByBasisAsync(variant, "Archive"));
        Assert.Equal(1, await CountByBasisAsync(variant, "Backcast"));
    }

    [Fact]
    public async Task An_imported_close_is_carried_forward_as_imported_and_never_as_our_own()
    {
        var variant = variants[1];
        await InsertDailyAsync(variant, DayBeforeYesterday, close: 50.00m, marketplaceCount: 1, totalQuantity: 9, listedValue: 0m, historyBasis: "Backcast");
        await InsertDailyAsync(variant, Yesterday, close: 51.00m, marketplaceCount: 1, totalQuantity: 9, listedValue: 0m, historyBasis: "Backcast");

        await RunJobAsync();

        Assert.Equal(new Daily(51.00m, 51.00m, 51.00m, 51.00m, 1, 9), await ReadDailyAsync(variant, Yesterday));
        Assert.Equal(new Daily(51.00m, 51.00m, 51.00m, 51.00m, 1, 9), await ReadDailyAsync(variant, Today));
        Assert.Equal(0, await CountByBasisAsync(variant, "Archive"));
        Assert.Equal(3, await CountByBasisAsync(variant, "Backcast"));
    }

    private Task<long> CountByBasisAsync(int variant, string historyBasis) =>
        ScalarAsync($"SELECT COUNT(*) FROM reference_price_daily WHERE variant_identifier = {variant} AND history_basis = '{historyBasis}'");

    private async Task RunJobAsync()
    {
        // A range smaller than the catalogue, so that every test also crosses the ranges.
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection([new("DailyRollup:VariantsPerStatement", "4")])
            .Build();
        await using var provider = fixture.CreateServiceProvider(services => services.AddDailyRollupJob(configuration));
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    /// <summary>The last variants of the catalogue, with every price row they may have in the sample data removed.</summary>
    private async Task<int[]> PickVariantsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        var picked = new List<int>();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT identifier FROM item_variants ORDER BY identifier DESC LIMIT 6";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                picked.Add(reader.GetInt32(0));
            }
        }

        Assert.Equal(6, picked.Count);
        var list = string.Join(',', picked);
        foreach (var table in new[] { "reference_price_daily", "reference_price_hourly", "reference_prices" })
        {
#pragma warning disable CA2100 // Fixed table names and integer identifiers.
            await ExecuteAsync(connection, $"DELETE FROM {table} WHERE variant_identifier IN ({list})");
#pragma warning restore CA2100
        }

        return [.. picked];
    }

    private async Task InsertHourlyAsync(params (int Variant, DateTime BucketStartUtc, decimal Price, int MarketplaceCount, int TotalQuantity)[] rows)
    {
        foreach (var row in rows)
        {
            await ExecuteAsync(
                "INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) "
                + "VALUES (@variant, @bucket, @price, @marketplaceCount, @totalQuantity)",
                ("@variant", row.Variant),
                ("@bucket", row.BucketStartUtc),
                ("@price", row.Price),
                ("@marketplaceCount", row.MarketplaceCount),
                ("@totalQuantity", row.TotalQuantity));
        }
    }

    private Task InsertDailyAsync(int variant, DateOnly date, decimal close, int marketplaceCount, int totalQuantity, decimal listedValue, string historyBasis = "Archive")
    {
        return ExecuteAsync(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, "
            + "marketplace_count, total_quantity, listed_value, history_basis) VALUES (@variant, @date, @close, @close, @close, @close, "
            + "@marketplaceCount, @totalQuantity, @listedValue, @historyBasis)",
            ("@historyBasis", historyBasis),
            ("@variant", variant),
            ("@date", date.ToDateTime(TimeOnly.MinValue)),
            ("@close", close),
            ("@marketplaceCount", marketplaceCount),
            ("@totalQuantity", totalQuantity),
            ("@listedValue", listedValue));
    }

    private Task InsertReferencePriceAsync(
        int variant,
        decimal price,
        int marketplaceCount,
        int totalQuantity,
        decimal listedValue,
        DateTime changedAtUtc)
    {
        return ExecuteAsync(
            "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, "
            + "price_changed_at_utc, calculated_at_utc) "
            + "VALUES (@variant, @price, @marketplaceCount, @totalQuantity, @listedValue, @changedAtUtc, @changedAtUtc)",
            ("@variant", variant),
            ("@price", price),
            ("@marketplaceCount", marketplaceCount),
            ("@totalQuantity", totalQuantity),
            ("@listedValue", listedValue),
            ("@changedAtUtc", changedAtUtc));
    }

    private async Task<Daily?> ReadDailyAsync(int variant, DateOnly date)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT open_price, high_price, low_price, close_price, marketplace_count, total_quantity "
            + "FROM reference_price_daily WHERE variant_identifier = @variant AND price_date = @date";
        command.Parameters.AddWithValue("@variant", variant);
        command.Parameters.AddWithValue("@date", date.ToDateTime(TimeOnly.MinValue));
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new Daily(
            reader.GetDecimal(0),
            reader.GetDecimal(1),
            reader.GetDecimal(2),
            reader.GetDecimal(3),
            reader.GetByte(4),
            reader.GetInt32(5));
    }

    private async Task<decimal> ReadListedValueAsync(int variant, DateOnly date)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT listed_value FROM reference_price_daily WHERE variant_identifier = @variant AND price_date = @date";
        command.Parameters.AddWithValue("@variant", variant);
        command.Parameters.AddWithValue("@date", date.ToDateTime(TimeOnly.MinValue));
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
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

    private sealed record Daily(
        decimal OpenPrice,
        decimal HighPrice,
        decimal LowPrice,
        decimal ClosePrice,
        byte MarketplaceCount,
        int TotalQuantity);
}
