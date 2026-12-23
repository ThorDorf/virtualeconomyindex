using System.Globalization;
using Microsoft.Extensions.Configuration;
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
/// <c>MoversJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). Some tests prepare four variants:
/// one eligible and three that each fail one filter (price, marketplaces, liquidity score).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_changes_no_row_the_second_time()
    {
        var clock = new FakeTimeProvider(SampleNow.AddMinutes(10));
        await RunJobAsync(clock);
        var checksum = await ChecksumAsync();

        clock.Advance(TimeSpan.FromHours(1));
        await RunJobAsync(clock);

        Assert.Equal(checksum, await ChecksumAsync());
    }

    [Fact]
    public async Task Each_filter_excludes_its_prepared_variant_and_window_keys_are_exact()
    {
        var variants = await PrepareVariantsAsync();

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        var listed = await ListAsync($"SELECT variant_identifier FROM movers_snapshots WHERE window_key = '24-hours' AND direction = 'Gainers' AND variant_identifier IN ({string.Join(',', variants)})");
        Assert.Equal([variants[0]], listed);
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM movers_snapshots WHERE window_key NOT IN ('24-hours', '7-days', '30-days')"));
        Assert.Equal(10.0m, await DecimalAsync($"SELECT previous_price FROM movers_snapshots WHERE window_key = '24-hours' AND variant_identifier = {variants[0]}"));
    }

    [Fact]
    public async Task An_item_that_is_rarely_traded_is_no_mover_where_the_game_publishes_its_trades()
    {
        var variants = await PrepareVariantsAsync();

        // No item has trades on 31 of 30 days.
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), new() { ["Movers:MinimumTradedDays:cs2"] = "31" });

        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE variant_identifier IN ({string.Join(',', variants)})"));
    }

    [Fact]
    public async Task Trades_take_the_place_of_marketplaces_and_liquidity_and_must_be_worth_enough()
    {
        var variants = await PrepareVariantsAsync();
        var listed = $"SELECT COUNT(DISTINCT variant_identifier) FROM movers_snapshots WHERE variant_identifier IN ({string.Join(',', variants)})";

        // Only the one that is too cheap stays out: neither the marketplaces nor the liquidity of the others counts here.
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), new() { ["Movers:MinimumTradedDays:cs2"] = "0", ["Movers:ListSize"] = "500" });
        Assert.Equal(3, await ScalarAsync(listed));

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(20)), new() { ["Movers:MinimumTradedDays:cs2"] = "0", ["Movers:MinimumDailyTradedValue:cs2"] = "1000000000000" });
        Assert.Equal(0, await ScalarAsync(listed));
    }

    [Fact]
    public async Task A_failed_insert_leaves_the_previous_snapshot()
    {
        var variants = await PrepareVariantsAsync();
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));
        var checksum = await ChecksumAsync();
        var game = (short)await ScalarAsync($"SELECT item.game_identifier FROM item_variants AS variant JOIN items AS item ON item.identifier = variant.item_identifier WHERE variant.identifier = {variants[0]}");
        await using var provider = CreateProvider(new FakeTimeProvider(SampleNow));
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IMoversStore>();
        // Variant 999999999 does not exist, so the foreign key rejects the insert after the delete has run.
        var broken = new MoversList(game, MoversWindowKeys.Hours24, MoversDirection.Gainers, [new MoverEntry(1, 999999999, 10m, 9m, 11.1111m)]);

        await Assert.ThrowsAsync<MySqlException>(() => store.ReplaceAsync(broken, SampleNow, CancellationToken.None));

        Assert.Equal(checksum, await ChecksumAsync());
    }

    /// <summary>Four variants with a reference price: eligible (12.5, +25 percent), too cheap, two marketplaces, liquidity 39.</summary>
    private async Task<long[]> PrepareVariantsAsync()
    {
        var variants = (await ListAsync("SELECT variant_identifier FROM reference_prices ORDER BY variant_identifier LIMIT 4")).ToArray();
        Assert.Equal(4, variants.Length);
        await ExecuteAsync("UPDATE reference_prices SET change_percent_24_hours = NULL, change_percent_7_days = NULL, change_percent_30_days = NULL");
        (decimal Price, int Marketplaces, int Liquidity)[] setups = [(12.5m, 3, 40), (0.99m, 3, 90), (12.5m, 2, 90), (12.5m, 3, 39)];
        for (var position = 0; position < 4; position++)
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"UPDATE reference_prices SET price = {setups[position].Price}, marketplace_count = {setups[position].Marketplaces}, liquidity_score = {setups[position].Liquidity}, change_percent_24_hours = 25 WHERE variant_identifier = {variants[position]}"));
        }

        return variants;
    }

    private ServiceProvider CreateProvider(FakeTimeProvider clock, Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MoversJob.json"), optional: false)
            .AddInMemoryCollection(settings)
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddMoversJob(configuration);
        });
    }

    private async Task RunJobAsync(FakeTimeProvider clock, Dictionary<string, string?>? settings = null)
    {
        await using var provider = CreateProvider(clock, settings);
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    private async Task ExecuteAsync(string statement) => await ScalarObjectAsync(statement);

    private async Task<long> ScalarAsync(string statement) =>
        Convert.ToInt64(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<decimal> DecimalAsync(string statement) =>
        Convert.ToDecimal(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<object?> ScalarObjectAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }

    private async Task<List<long>> ListAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        var values = new List<long>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture));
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
        Assert.True(await reader.ReadAsync());
        return reader.GetInt64(1);
    }
}
