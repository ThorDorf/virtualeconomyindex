using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HistoryBackcastJob;

/// <summary>
/// <c>HistoryBackcastJob</c> against MySQL 8.4 with the sample data (rule 13). The variant under test has its first own close on
/// 2026-12-20, imported prices before and after it, and every other variant only sample closes.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HistoryBackcastJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private long variant;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variant = await ScalarAsync("SELECT MIN(variant_identifier) FROM reference_price_daily WHERE price_date = '2026-12-25'");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date < '2026-12-20'");
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 10 WHERE variant_identifier = {variant} AND price_date = '2026-12-20'");
        await ExecuteAsync("DELETE FROM exchange_rates");
        await ExecuteAsync(
            "INSERT INTO exchange_rates (currency_identifier, rate_date, units_per_united_states_dollar, source_name, imported_at_utc) "
            + "SELECT identifier, '2026-12-16', 0.8, 'EuropeanCentralBank', '2026-12-31 00:00:00' FROM currencies WHERE code = 'EUR' "
            + "UNION ALL SELECT identifier, '2026-12-17', 0.5, 'EuropeanCentralBank', '2026-12-31 00:00:00' FROM currencies WHERE code = 'EUR'");
        await AddPointAsync("SteamListingHistory", "2026-12-16", 10m, "EUR", 4);
        await AddPointAsync("SteamListingHistory", "2026-12-17", 10m, "EUR", 5);
        await AddPointAsync("CsFloatHistory", "2026-12-17", 99m, "USD", 6);
        await AddPointAsync("CsFloatHistory", "2026-12-18", 21m, "USD", 7);
        await AddPointAsync("SteamListingHistory", "2026-12-20", 20m, "USD", 8);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_days_before_the_first_own_close_are_backcast_and_no_archive_row_changes()
    {
        var archive = await ArchiveRowsAsync();

        var result = await RunAsync(null);

        Assert.True(result.IsComplete);
        Assert.Equal(archive, await ArchiveRowsAsync());
        Assert.Equal(
            ["2026-12-16 6.2500 1 4", "2026-12-17 10.0000 1 5", "2026-12-18 10.0000 1 5", "2026-12-19 10.0000 1 5"],
            await ListAsync(
                "SELECT CONCAT_WS(' ', price_date, close_price, marketplace_count, total_quantity) FROM reference_price_daily "
                + $"WHERE variant_identifier = {variant} AND history_basis = 'Backcast' AND open_price = close_price AND high_price = close_price AND low_price = close_price ORDER BY price_date"));
        Assert.Equal(4, await ScalarAsync("SELECT COUNT(*) FROM reference_price_daily WHERE history_basis = 'Backcast'"));
    }

    [Fact]
    public async Task Running_the_job_twice_changes_no_row()
    {
        await RunAsync(null);
        var rows = await AllRowsAsync();

        await RunAsync(null);

        Assert.Equal(rows, await AllRowsAsync());
    }

    [Fact]
    public async Task A_later_run_reads_only_series_imported_since_the_previous_run()
    {
        await RunAsync(null);
        await ExecuteAsync($"UPDATE source_price_daily SET price_amount = 15 WHERE variant_identifier = {variant} AND price_date = '2026-12-17' AND source_name = 'SteamListingHistory'");

        var unchanged = await RunAsync(new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc));
        await ExecuteAsync($"UPDATE source_price_daily SET imported_at_utc = '2027-01-01 11:30:00' WHERE variant_identifier = {variant}");
        var changed = await RunAsync(new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc));

        Assert.Equal(0, unchanged.ProcessedCount);
        Assert.Equal(1, changed.ProcessedCount);
        Assert.Equal(["15.0000"], await CloseAsync("2026-12-17"));
    }

    [Fact]
    public async Task An_archive_row_survives_an_upsert_of_the_same_day()
    {
        var before = await ArchiveRowsAsync();
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IHistoryBackcastStore>()
            .UpsertAsync([new BackcastDay((int)variant, new DateOnly(2026, 12, 25), 1234m, 1)], 1000, CancellationToken.None);

        Assert.Equal(before, await ArchiveRowsAsync());
    }

    [Fact]
    public async Task A_variant_waits_for_its_first_own_close_and_is_scaled_again_when_that_close_is_final()
    {
        // The clock stands at 2027-01-01 12:00.
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant}");
        await ExecuteAsync($"UPDATE source_price_daily SET price_date = '2026-12-30' WHERE variant_identifier = {variant} AND price_date = '2026-12-20'");
        await RunAsync(null);
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM reference_price_daily WHERE variant_identifier = {variant}"));

        var sameDay = new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc);
        await AddOwnCloseAsync("2027-01-01", 40m);
        Assert.Equal(1, (await RunAsync(sameDay)).ProcessedCount);
        Assert.Equal(["40.0000"], await CloseAsync("2026-12-31"));

        // Once done, the rest of the day has nothing to do.
        Assert.Equal(0, (await RunAsync(sameDay)).ProcessedCount);

        // The first run after the day after it uses its final close.
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date >= '2026-12-30'");
        await AddOwnCloseAsync("2026-12-30", 30m);
        Assert.Equal(1, (await RunAsync(new DateTime(2026, 12, 31, 23, 30, 0, DateTimeKind.Utc))).ProcessedCount);
        Assert.Equal(["30.0000"], await CloseAsync("2026-12-29"));
        Assert.Equal(0, (await RunAsync(sameDay)).ProcessedCount);
    }

    [Fact]
    public async Task A_passed_deadline_continues_later()
    {
        var first = await RunAsync(null, variantsPerBatch: 1, secondsToDeadline: -1);
        var second = await RunAsync(null, variantsPerBatch: 1, savedState: first.SavedState);

        Assert.StartsWith(variant.ToString(CultureInfo.InvariantCulture) + "|", first.SavedState, StringComparison.Ordinal);
        Assert.Equal(0, second.ProcessedCount);
        Assert.True(second.IsComplete);
    }

    [Fact]
    public async Task A_changed_setting_recalculates_every_variant_once()
    {
        var previousSuccess = new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc);
        await RunAsync(null);
        Assert.Equal(0, (await RunAsync(previousSuccess)).ProcessedCount);

        // The position of a run with the old setting does not count.
        var first = await RunAsync(previousSuccess, savedState: "99999999", medianSaleWindowDays: 5);

        Assert.Equal(1, first.ProcessedCount);
        Assert.Equal(["8.1250"], await CloseAsync("2026-12-16"));
        Assert.Equal(0, (await RunAsync(previousSuccess, medianSaleWindowDays: 5)).ProcessedCount);
    }

    [Fact]
    public async Task A_recalculation_removes_the_days_of_a_variant_that_no_source_fits_any_more()
    {
        await RunAsync(null);
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 100000 WHERE variant_identifier = {variant} AND price_date = '2026-12-20'");

        await RunAsync(null, medianSaleWindowDays: 5);

        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM reference_price_daily WHERE variant_identifier = {variant} AND history_basis = 'Backcast'"));
    }

    [Fact]
    public async Task Own_prices_from_before_the_start_are_replaced_once_and_the_first_own_day_keeps_its_close()
    {
        const string From = "2026-12-22T16:00:00Z";
        var previousSuccess = new DateTime(2027, 1, 1, 11, 0, 0, DateTimeKind.Utc);
        var other = await ScalarAsync($"SELECT MIN(variant_identifier) FROM reference_price_daily WHERE variant_identifier <> {variant} AND price_date = '2026-12-25'");
        await ExecuteAsync($"UPDATE reference_price_daily SET open_price = 999, high_price = 999, close_price = 40 WHERE variant_identifier = {variant} AND price_date = '2026-12-22'");
        await ExecuteAsync("DELETE FROM reference_price_hourly");
        await ExecuteAsync(
            "INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES "
            + $"({variant}, '2026-12-22 15:00:00', 999, 3, 1), ({variant}, '2026-12-22 16:00:00', 40, 3, 1), ({other}, '2026-12-21 10:00:00', 5, 3, 1)");
        await RunAsync(null);

        var result = await RunAsync(previousSuccess, ownPricesFrom: From);

        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(["40.0000"], await CloseAsync("2026-12-21"));
        Assert.Equal(["40.0000"], await CloseAsync("2026-12-20"));
        Assert.Equal(
            ["40.0000 40.0000 40.0000 40.0000 Archive"],
            await ListAsync($"SELECT CONCAT_WS(' ', open_price, high_price, low_price, close_price, history_basis) FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date = '2026-12-22'"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM reference_price_daily WHERE history_basis = 'Archive' AND price_date < '2026-12-22'"));
        Assert.Equal(["2026-12-22 16:00:00"], await ListAsync("SELECT CAST(bucket_start_utc AS CHAR(19)) FROM reference_price_hourly"));
        Assert.Equal(0, (await RunAsync(previousSuccess, ownPricesFrom: From)).ProcessedCount);
    }

    [Fact]
    public async Task Days_of_another_source_before_the_first_day_of_the_series_are_deleted()
    {
        await AddOwnCloseAsync("2026-12-12", 66m);
        await ExecuteAsync($"UPDATE reference_price_daily SET history_basis = 'Backcast' WHERE variant_identifier = {variant} AND price_date = '2026-12-12'");

        await RunAsync(null);

        Assert.Empty(await CloseAsync("2026-12-12"));
        Assert.Equal(["6.2500"], await CloseAsync("2026-12-16"));
    }

    private Task AddOwnCloseAsync(string day, decimal price) => ExecuteAsync(string.Create(
        CultureInfo.InvariantCulture,
        $"INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) VALUES ({variant}, '{day}', {price}, {price}, {price}, {price}, 3, 1, 0, 'Archive')"));

    private Task<List<string>> CloseAsync(string day) => ListAsync($"SELECT close_price FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date = '{day}'");

    private async Task<JobStepResult> RunAsync(DateTime? previousSuccess, int variantsPerBatch = 20, int secondsToDeadline = 45, string? savedState = null, int medianSaleWindowDays = 1, string? ownPricesFrom = null)
    {
        await using var provider = CreateProvider(variantsPerBatch, medianSaleWindowDays, ownPricesFrom);
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "HistoryBackcastJob");
        var now = DatabaseFixture.SampleNowUtc;
        return await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(secondsToDeadline), now, previousSuccess, savedState), CancellationToken.None);
    }

    private ServiceProvider CreateProvider(int variantsPerBatch = 20, int medianSaleWindowDays = 1, string? ownPricesFrom = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"), optional: false)
            .AddInMemoryCollection(
            [
                new("HistoryBackcast:OwnPricesFromUtc", ownPricesFrom),
                new("HistoryBackcast:MinimumPriceDays", "1"),
                new("HistoryBackcast:MinimumNeighbourPrices", "0"),
                new("HistoryBackcast:VariantsPerBatch", variantsPerBatch.ToString(CultureInfo.InvariantCulture)),
                new("HistoryBackcast:MedianSaleWindowDays", medianSaleWindowDays.ToString(CultureInfo.InvariantCulture)),
            ])
            .Build();
        return fixture.CreateServiceProvider(services => services.AddHistoryBackcastJob(configuration));
    }

    private Task AddPointAsync(string source, string day, decimal price, string currency, int volume) => ExecuteAsync(string.Create(
        CultureInfo.InvariantCulture,
        $"INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) VALUES ({variant}, '{source}', '{day}', 'MedianSale', {price}, '{currency}', {volume}, '2026-12-31 00:00:00')"));

    private Task<List<string>> ArchiveRowsAsync() => RowsAsync("WHERE history_basis = 'Archive'");

    private Task<List<string>> AllRowsAsync() => RowsAsync(string.Empty);

    private Task<List<string>> RowsAsync(string filter) => ListAsync(
        "SELECT CONCAT_WS('|', variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
        + $"FROM reference_price_daily {filter} ORDER BY variant_identifier, price_date");

    private async Task<long> ScalarAsync(string statement) => long.Parse((await ListAsync(statement)).Single(), CultureInfo.InvariantCulture);

    private async Task<List<string>> ListAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            values.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture)!);
        }

        return values;
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
