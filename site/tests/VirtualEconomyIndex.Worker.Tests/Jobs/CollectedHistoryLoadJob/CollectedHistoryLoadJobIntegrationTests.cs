using System.Globalization;
using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.CollectedHistoryLoadJob;

/// <summary><c>CollectedHistoryLoadJob</c> with real files against MySQL 8.4 with the sample data (rule 13).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CollectedHistoryLoadJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Header = "collected-history-1\tcs2\t\tSteamListingHistory\tMedianSale\tUSD";

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("collected-history");
    private long variant;
    private string name = string.Empty;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variant = await ScalarAsync(
            "SELECT MIN(daily.variant_identifier) FROM reference_price_daily AS daily JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier "
            + "WHERE daily.price_date = '2026-12-25' AND variant.market_hash_name IS NOT NULL");
        name = (await ListAsync($"SELECT market_hash_name FROM item_variants WHERE identifier = {variant}")).Single();
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date < '2026-12-20'");
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 10 WHERE variant_identifier = {variant} AND price_date = '2026-12-20'");
    }

    public async Task DisposeAsync()
    {
        directory.Delete(recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task The_history_of_a_file_is_stored_and_drawn_in_the_same_step()
    {
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4,,5:6,5:7");

        var result = await RunAsync();

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(
            ["2026-12-17 MedianSale 5.0000 USD 4", "2026-12-19 MedianSale 5.0000 USD 6", "2026-12-20 MedianSale 5.0000 USD 7"],
            await ListAsync($"SELECT CONCAT_WS(' ', price_date, price_kind, price_amount, currency_code, volume) FROM source_price_daily WHERE variant_identifier = {variant} AND source_name = 'SteamListingHistory' ORDER BY price_date"));
        Assert.Equal(["10.0000", "10.0000", "10.0000"], await BackcastAsync());
    }

    [Fact]
    public async Task A_loaded_file_is_not_read_again()
    {
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4,5:5,5:6,5:7");
        await RunAsync();
        await ExecuteAsync($"DELETE FROM source_price_daily WHERE variant_identifier = {variant}");

        Assert.Equal(0, (await RunAsync()).ProcessedCount);
    }

    [Fact]
    public async Task A_series_that_an_import_has_stored_already_is_passed()
    {
        await ExecuteAsync(
            "INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) VALUES "
            + $"({variant}, 'SteamListingHistory', '2026-12-17', 'MedianSale', 8, 'USD', 1, '2026-12-31 00:00:00'), ({variant}, 'SteamListingHistory', '2026-12-18', 'MedianSale', 8, 'USD', 1, '2026-12-31 00:00:00')");
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4,5:5");

        Assert.Equal(0, (await RunAsync()).ProcessedCount);
        Assert.Equal(["8.0000", "8.0000"], await ListAsync($"SELECT price_amount FROM source_price_daily WHERE variant_identifier = {variant} AND source_name = 'SteamListingHistory'"));
    }

    [Fact]
    public async Task A_series_without_its_newest_days_is_written_again()
    {
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-01\t{string.Join(',', Enumerable.Repeat("5:4", 20))}");
        await RunAsync();
        await ExecuteAsync($"DELETE FROM source_price_daily WHERE variant_identifier = {variant} AND price_date = '2026-12-20'");
        await ExecuteAsync("DELETE FROM job_state WHERE job_name = 'CollectedHistoryProgress'");

        Assert.Equal(1, (await RunAsync()).ProcessedCount);
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM source_price_daily WHERE variant_identifier = {variant} AND price_date = '2026-12-20'"));
    }

    [Fact]
    public async Task A_damaged_file_does_not_hold_up_the_next_one()
    {
        await File.WriteAllTextAsync(Path.Combine(directory.FullName, "0-damaged.txt.gz"), "not a compressed file");
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4,5:5");

        var result = await RunAsync();

        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.True(result.IsComplete);
    }

    [Fact]
    public async Task A_file_waits_until_its_items_are_in_the_catalogue()
    {
        WriteFile("1-other.txt.gz", Header.Replace("\t\t", "\tno-such-marketplace\t", StringComparison.Ordinal), "1\t2026-12-17\t5:4");
        WriteFile("2-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4,5:5");

        var first = await RunAsync();
        var tooEarly = await RunAsync(minutesLater: 5);

        Assert.Equal(1, first.ProcessedCount);
        Assert.Equal("Every file is loaded or waits for its catalogue.", tooEarly.Summary);

        WriteFile("1-other.txt.gz", Header, $"{name}\t2026-12-10\t5:4,5:5,5:6");
        Assert.Equal(1, (await RunAsync(minutesLater: 15)).ProcessedCount);
    }

    [Fact]
    public async Task A_file_is_read_again_later_when_too_few_of_its_items_are_in_the_catalogue()
    {
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-12-17\t5:4", "not in the catalogue\t2026-12-17\t5:4");

        Assert.Equal(1, (await RunAsync()).ProcessedCount);
        Assert.Equal("Every file is loaded or waits for its catalogue.", (await RunAsync(minutesLater: 5)).Summary);
        Assert.Equal("0 series loaded, 0 of 1 files left.", (await RunAsync(minutesLater: 15)).Summary);
    }

    [Fact]
    public async Task The_items_of_a_marketplace_are_found_by_their_identifier_there()
    {
        var marketplace = (await ListAsync("SELECT slug FROM marketplaces ORDER BY identifier LIMIT 1")).Single();
        await ExecuteAsync(
            "INSERT INTO marketplace_variant_mappings (marketplace_identifier, external_item_identifier, variant_identifier) "
            + $"SELECT identifier, '4151', {variant} FROM marketplaces WHERE slug = '{marketplace}'");
        WriteFile("1-cs2.txt.gz", Header.Replace("\t\t", $"\t{marketplace}\t", StringComparison.Ordinal), "4151\t2026-01-17\t5:4");

        Assert.Equal(1, (await RunAsync()).ProcessedCount);
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM source_price_daily WHERE variant_identifier = {variant} AND price_date = '2026-01-17'"));
    }

    [Fact]
    public async Task A_step_that_reaches_its_deadline_goes_on_where_it_stopped()
    {
        var other = (await ListAsync($"SELECT market_hash_name FROM item_variants WHERE market_hash_name IS NOT NULL AND identifier <> {variant} ORDER BY identifier LIMIT 1")).Single();
        WriteFile("1-cs2.txt.gz", Header, $"{name}\t2026-01-17\t5:4", $"{other}\t2026-01-17\t5:4");

        var time = new SteppingTimeProvider(DatabaseFixture.SampleNowUtc, TimeSpan.FromSeconds(1));
        var first = await RunAsync(itemsPerBatch: 1, time: time, secondsToDeadline: 6);
        Assert.False(first.IsComplete);
        Assert.Equal(1, first.ProcessedCount);

        var second = await RunAsync(itemsPerBatch: 1);
        Assert.True(second.IsComplete);
        Assert.Equal(1, second.ProcessedCount);
    }

    [Fact]
    public async Task Without_files_there_is_nothing_to_do() =>
        Assert.Equal("No collected history came with this release.", (await RunAsync()).Summary);

    private void WriteFile(string fileName, params string[] lines)
    {
        using var writer = new StreamWriter(new GZipStream(File.Create(Path.Combine(directory.FullName, fileName)), CompressionLevel.Fastest), new UTF8Encoding(false));
        foreach (var line in lines)
        {
            writer.Write(line + "\n");
        }
    }

    private async Task<JobStepResult> RunAsync(int minutesLater = 0, int itemsPerBatch = 20, TimeProvider? time = null, int secondsToDeadline = 45)
    {
        var now = DatabaseFixture.SampleNowUtc.AddMinutes(minutesLater);
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"), optional: false)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.CollectedHistoryLoadJob.json"), optional: false)
            .AddInMemoryCollection(
            [
                new("HistoryBackcast:OwnPricesFromUtc", null),
                new("HistoryBackcast:MinimumPriceDays", "1"),
                new("HistoryBackcast:MinimumNeighbourPrices", "0"),
                new("CollectedHistory:Directory", directory.FullName),
                new("CollectedHistory:ItemsPerBatch", itemsPerBatch.ToString(CultureInfo.InvariantCulture)),
            ])
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(time ?? new SteppingTimeProvider(now, TimeSpan.Zero));
            services.TryAddSingleton<IHostEnvironment>(new HostingEnvironment { ContentRootPath = directory.FullName });
            services.AddSourceHistoryWriter(configuration);
            services.AddHistoryBackcastJob(configuration);
            services.AddCollectedHistoryLoadJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "CollectedHistoryLoadJob");
        return await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(secondsToDeadline), now, null, null), CancellationToken.None);
    }

    private Task<List<string>> BackcastAsync() => ListAsync(
        $"SELECT close_price FROM reference_price_daily WHERE variant_identifier = {variant} AND history_basis = 'Backcast' ORDER BY price_date");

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

    /// <summary>A clock that moves on by a fixed time whenever it is read.</summary>
    private sealed class SteppingTimeProvider(DateTime startUtc, TimeSpan step) : TimeProvider
    {
        private DateTimeOffset now = new(startUtc, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            now += step;
            return now;
        }
    }
}
