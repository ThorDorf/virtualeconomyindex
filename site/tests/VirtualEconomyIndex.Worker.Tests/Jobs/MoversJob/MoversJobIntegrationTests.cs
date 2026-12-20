using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.MoversJob.MoversJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary>
/// <c>MoversJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The hand-made scenarios remove
/// every reference price of the sample data first, so the expected lists are a few prepared variants. The class resets the
/// database when it finishes.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        await RunJobAsync(SampleNow.AddMinutes(10));
        var rowCount = await ScalarAsync("SELECT COUNT(*) FROM movers_snapshots");
        var checksum = await ChecksumAsync();

        await RunJobAsync(SampleNow.AddMinutes(10));

        Assert.True(rowCount > 0);
        Assert.Equal(rowCount, await ScalarAsync("SELECT COUNT(*) FROM movers_snapshots"));
        Assert.Equal(checksum, await ChecksumAsync());
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE calculated_at_utc <> '{SampleNow.AddMinutes(10):yyyy-MM-dd HH:mm:ss}'"));
        Assert.Equal(
            ["24-hours", "30-days", "7-days"],
            await StringsAsync("SELECT DISTINCT window_key FROM movers_snapshots ORDER BY window_key"));
    }

    [Fact]
    public async Task A_later_run_replaces_the_rows_of_the_earlier_snapshot()
    {
        await RunJobAsync(SampleNow.AddMinutes(10));
        var firstIdentifier = await ScalarAsync("SELECT MIN(identifier) FROM movers_snapshots");

        await RunJobAsync(SampleNow.AddHours(1));

        Assert.True(await ScalarAsync("SELECT MIN(identifier) FROM movers_snapshots") > firstIdentifier);
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE calculated_at_utc <> '{SampleNow.AddHours(1):yyyy-MM-dd HH:mm:ss}'"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM (SELECT game_identifier, window_key, direction, position FROM movers_snapshots GROUP BY 1, 2, 3, 4 HAVING COUNT(*) > 1) AS duplicated"));
    }

    [Fact]
    public async Task Each_filter_excludes_one_prepared_variant_and_the_lists_are_ranked_with_the_previous_price()
    {
        var variants = await PrepareVariantsAsync(9);
        await InsertReferencePriceAsync(variants[0], 10.00m, marketplaceCount: 3, liquidityScore: 70, change24: 25.0000m, change7: 10m, change30: -5m);
        await InsertReferencePriceAsync(variants[1], 20.00m, marketplaceCount: 4, liquidityScore: 40, change24: 50.0000m, change7: null, change30: -10m);
        await InsertReferencePriceAsync(variants[2], 0.99m, marketplaceCount: 5, liquidityScore: 90, change24: 900m, change7: 900m, change30: -90m);
        await InsertReferencePriceAsync(variants[3], 30.00m, marketplaceCount: 2, liquidityScore: 90, change24: 800m, change7: 800m, change30: -80m);
        await InsertReferencePriceAsync(variants[4], 40.00m, marketplaceCount: 5, liquidityScore: 39, change24: 700m, change7: 700m, change30: -70m);
        await InsertReferencePriceAsync(variants[5], 50.00m, marketplaceCount: 5, liquidityScore: null, change24: 600m, change7: 600m, change30: -60m);
        await InsertReferencePriceAsync(variants[6], 60.00m, marketplaceCount: 6, liquidityScore: 80, change24: 0m, change7: 0m, change30: 0m);
        await InsertReferencePriceAsync(variants[7], 80.00m, marketplaceCount: 6, liquidityScore: 80, change24: -20.0000m, change7: 10m, change30: -25m);
        await InsertReferencePriceAsync(variants[8], 5.00m, marketplaceCount: 3, liquidityScore: 50, change24: 25.0000m, change7: -2m, change30: null);

        await RunJobAsync(SampleNow.AddMinutes(10));

        var game = variants[0].GameIdentifier;
        var stamp = SampleNow.AddMinutes(10);
        Assert.Equal(
            [
                new SnapshotRow(1, variants[1].Identifier, 20.00m, 13.3333m, 50.0000m, stamp),
                new SnapshotRow(2, variants[0].Identifier, 10.00m, 8.0000m, 25.0000m, stamp),
                new SnapshotRow(3, variants[8].Identifier, 5.00m, 4.0000m, 25.0000m, stamp),
            ],
            await ReadRowsAsync(game, "24-hours", "Gainers"));
        Assert.Equal(
            [new SnapshotRow(1, variants[7].Identifier, 80.00m, 100.0000m, -20.0000m, stamp)],
            await ReadRowsAsync(game, "24-hours", "Losers"));

        // The variant without a 7-day change is out of that window; variant 8 has a 7-day loss.
        Assert.Equal([variants[0].Identifier, variants[7].Identifier], (await ReadRowsAsync(game, "7-days", "Gainers")).Select(row => row.VariantIdentifier).Order());
        Assert.Equal([variants[8].Identifier], (await ReadRowsAsync(game, "7-days", "Losers")).Select(row => row.VariantIdentifier));
        Assert.Equal(
            [variants[7].Identifier, variants[1].Identifier, variants[0].Identifier],
            (await ReadRowsAsync(game, "30-days", "Losers")).Select(row => row.VariantIdentifier));
        Assert.Empty(await ReadRowsAsync(game, "30-days", "Gainers"));

        // The zero change appears in no list.
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE variant_identifier = {variants[6].Identifier}"));
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE variant_identifier IN ({variants[2].Identifier}, {variants[3].Identifier}, {variants[4].Identifier}, {variants[5].Identifier})"));
    }

    [Fact]
    public async Task A_failed_run_leaves_the_previous_snapshot_of_the_list_that_failed()
    {
        await RunJobAsync(SampleNow.AddMinutes(10));
        var before = await ReadAllRowsAsync();
        Assert.NotEmpty(before);
        var failing = before.First(row => row.Direction == "Losers" && row.WindowKey == "7-days");

        // A trigger refuses the insert of one list after the delete of its old rows has run, inside the same transaction.
        await ExecuteAsync("DROP TRIGGER IF EXISTS movers_snapshots_forced_failure");
        await ExecuteAsync(
            "CREATE TRIGGER movers_snapshots_forced_failure BEFORE INSERT ON movers_snapshots FOR EACH ROW "
            + $"BEGIN IF NEW.window_key = '7-days' AND NEW.direction = 'Losers' THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'forced'; END IF; END");
        try
        {
            await ExecuteAsync("UPDATE reference_prices SET change_percent_7_days = change_percent_7_days - 1 WHERE change_percent_7_days IS NOT NULL");

            await Assert.ThrowsAsync<MySqlException>(() => RunJobAsync(SampleNow.AddHours(1)));

            var after = await ReadAllRowsAsync();
            Assert.Contains(failing, after);
            Assert.Equal(
                before.Where(row => row.WindowKey == "7-days" && row.Direction == "Losers" && row.GameIdentifier == failing.GameIdentifier),
                after.Where(row => row.WindowKey == "7-days" && row.Direction == "Losers" && row.GameIdentifier == failing.GameIdentifier));
        }
        finally
        {
            await ExecuteAsync("DROP TRIGGER IF EXISTS movers_snapshots_forced_failure");
        }
    }

    [Fact]
    public async Task The_store_rolls_back_the_delete_when_the_insert_fails()
    {
        await RunJobAsync(SampleNow.AddMinutes(10));
        var before = await ReadAllRowsAsync();
        var game = before[0].GameIdentifier;
        var kept = before.Where(row => row.GameIdentifier == game && row.WindowKey == "24-hours" && row.Direction == "Gainers").ToList();
        Assert.NotEmpty(kept);

        await using var provider = fixture.CreateServiceProvider(services => services.AddMoversJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IMoversStore>();

        // Variant 2147483647 does not exist, so the foreign key refuses the insert after the delete.
        await Assert.ThrowsAsync<MySqlException>(() => store.ReplaceSnapshotAsync(
            game,
            "24-hours",
            MoversDirection.Gainers,
            [new MoversEntry(1, int.MaxValue, 1m, 1m, 1m)],
            SampleNow.AddHours(1),
            CancellationToken.None));

        Assert.Equal(kept, (await ReadAllRowsAsync()).Where(row => row.GameIdentifier == game && row.WindowKey == "24-hours" && row.Direction == "Gainers"));
        Assert.Equal(before.Count, await ScalarAsync("SELECT COUNT(*) FROM movers_snapshots"));
    }

    private async Task RunJobAsync(DateTime now)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(DateTime.SpecifyKind(now, DateTimeKind.Utc)));
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddMoversJob(fixture.SampleConfiguration);
            services.AddSingleton<TimeProvider>(clock);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    /// <summary>Removes every reference price and returns <paramref name="count"/> variants of the first game.</summary>
    private async Task<List<VariantReference>> PrepareVariantsAsync(int count)
    {
        await ExecuteAsync("DELETE FROM reference_prices");
        var variants = new List<VariantReference>();
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT identifier, game_identifier FROM item_variants WHERE game_identifier = (SELECT MIN(game_identifier) FROM item_variants) ORDER BY identifier LIMIT @count";
        command.Parameters.AddWithValue("@count", count);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            variants.Add(new VariantReference(reader.GetInt32(0), reader.GetInt16(1)));
        }

        Assert.Equal(count, variants.Count);
        return variants;
    }

    private Task InsertReferencePriceAsync(
        VariantReference variant,
        decimal price,
        int marketplaceCount,
        int? liquidityScore,
        decimal? change24,
        decimal? change7,
        decimal? change30)
    {
        return ExecuteAsync(
            "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, change_percent_24_hours, "
            + "change_percent_7_days, change_percent_30_days, liquidity_score, price_changed_at_utc, calculated_at_utc) "
            + "VALUES (@variant, @price, @marketplaceCount, 10, 0, @change24, @change7, @change30, @liquidityScore, @now, @now)",
            ("@variant", variant.Identifier),
            ("@price", price),
            ("@marketplaceCount", marketplaceCount),
            ("@change24", change24),
            ("@change7", change7),
            ("@change30", change30),
            ("@liquidityScore", liquidityScore),
            ("@now", SampleNow));
    }

    private async Task<List<SnapshotRow>> ReadRowsAsync(short game, string windowKey, string direction)
    {
        return (await ReadAllRowsAsync())
            .Where(row => row.GameIdentifier == game && row.WindowKey == windowKey && row.Direction == direction)
            .Select(row => new SnapshotRow(row.Position, row.VariantIdentifier, row.Price, row.PreviousPrice, row.ChangePercent, row.CalculatedAtUtc))
            .ToList();
    }

    private async Task<List<StoredRow>> ReadAllRowsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT game_identifier, window_key, direction, position, variant_identifier, price, previous_price, change_percent, calculated_at_utc "
            + "FROM movers_snapshots ORDER BY game_identifier, window_key, direction, position";
        var rows = new List<StoredRow>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new StoredRow(
                reader.GetInt16(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt16(3),
                reader.GetInt32(4),
                reader.GetDecimal(5),
                reader.GetDecimal(6),
                reader.GetDecimal(7),
                DateTime.SpecifyKind(reader.GetDateTime(8), DateTimeKind.Utc)));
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
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task<List<string>> StringsAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    private async Task<long> ChecksumAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "CHECKSUM TABLE movers_snapshots";
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return reader.GetInt64(1);
    }

    private async Task ExecuteAsync(string statement, params (string Name, object? Value)[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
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

    private sealed record VariantReference(int Identifier, short GameIdentifier);

    private sealed record SnapshotRow(int Position, int VariantIdentifier, decimal Price, decimal PreviousPrice, decimal ChangePercent, DateTime CalculatedAtUtc)
    {
        public SnapshotRow(short position, int variantIdentifier, decimal price, decimal previousPrice, decimal changePercent, DateTime calculatedAtUtc)
            : this((int)position, variantIdentifier, price, previousPrice, changePercent, calculatedAtUtc)
        {
        }
    }

    private sealed record StoredRow(
        short GameIdentifier,
        string WindowKey,
        string Direction,
        short Position,
        int VariantIdentifier,
        decimal Price,
        decimal PreviousPrice,
        decimal ChangePercent,
        DateTime CalculatedAtUtc);
}
