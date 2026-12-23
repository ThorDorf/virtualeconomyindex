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
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), new() { ["Movers:Games:cs2:MinimumTradedDays"] = "31" });

        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM movers_snapshots WHERE variant_identifier IN ({string.Join(',', variants)})"));
    }

    [Fact]
    public async Task A_game_with_rules_of_its_own_lists_only_well_traded_items_whose_price_holds()
    {
        var variants = await PrepareVariantsAsync();
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = NULL WHERE variant_identifier IN ({string.Join(',', variants)})");
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE variant_identifier IN ({string.Join(',', variants)})");

        // Variant 0 is traded and holds its price, variant 2 is hardly traded, variant 3 was as dear 24 hours ago for one hour.
        foreach (var (variant, trades, highestAtStart) in new[] { (variants[0], 100, 10m), (variants[2], 1, 10m), (variants[3], 100, 13m) })
        {
            await ExecuteAsync(FormattableString.Invariant($"UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = {trades} WHERE variant_identifier = {variant} ORDER BY marketplace_identifier LIMIT 1"));
            await AddHourlyPricesAsync(variant, (0, 12.5m), (5, 12.4m), (24, 10m), (26, highestAtStart));
        }

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), RulesForSteadyPrices("100"));

        Assert.Equal([variants[0]], await ListAsync("SELECT variant_identifier FROM movers_snapshots WHERE window_key = '24-hours'"));
    }

    [Fact]
    public async Task An_exchange_with_published_trades_lists_only_items_traded_on_most_days_for_enough()
    {
        var variants = await PrepareVariantsAsync();

        // Variant 0 is traded every day for 100, variant 2 every day for nothing, variant 3 for 100 on two days only.
        foreach (var (variant, days, volume) in new[] { (variants[0], 28, 10), (variants[2], 28, 0), (variants[3], 2, 150) })
        {
            await ExecuteAsync($"DELETE FROM source_price_daily WHERE variant_identifier = {variant}");
            for (var day = 1; day <= days; day++)
            {
                await ExecuteAsync($"INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) VALUES ({variant}, 'SampleTrades', UTC_DATE() - INTERVAL {day} DAY, 'average', 10, 'USD', {volume}, UTC_TIMESTAMP())");
            }
        }

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), new()
        {
            ["Movers:Games:cs2:MinimumMarketplaces"] = "1",
            ["Movers:Games:cs2:MinimumLiquidityScore"] = "0",
            ["Movers:Games:cs2:MinimumTradedDays"] = "25",
            ["Movers:Games:cs2:MinimumDailyTradedValue"] = "50",
        });

        Assert.Equal([variants[0]], await ListAsync($"SELECT variant_identifier FROM movers_snapshots WHERE window_key = '24-hours' AND variant_identifier IN ({string.Join(',', variants)})"));
    }

    [Fact]
    public async Task A_price_that_stayed_the_same_counts_in_the_hours_without_a_row()
    {
        var variants = await PrepareVariantsAsync();
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE variant_identifier IN ({string.Join(',', variants)})");

        // Variant 0 holds its price. Variant 2 was at 10 until an hour ago. Variant 3 cost 13 until 25 hours ago.
        await AddHourlyPricesAsync(variants[0], (5, 12.5m), (72, 10m));
        await AddHourlyPricesAsync(variants[2], (1, 12.5m), (72, 10m));
        await AddHourlyPricesAsync(variants[3], (5, 12.5m), (25, 10m), (72, 13m));

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), RulesForSteadyPrices(null));

        Assert.Equal([variants[0]], await ListAsync("SELECT variant_identifier FROM movers_snapshots WHERE window_key = '24-hours'"));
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

    private static Dictionary<string, string?> RulesForSteadyPrices(string? minimumDailyTradedValue) => new()
    {
        ["Movers:Games:cs2:MinimumMarketplaces"] = "1",
        ["Movers:Games:cs2:MinimumLiquidityScore"] = "0",
        ["Movers:Games:cs2:MinimumDailyTradedValue"] = minimumDailyTradedValue,
        ["Movers:Games:cs2:SteadyPrices:RecentHours"] = "3",
    };

    private async Task AddHourlyPricesAsync(long variant, params (int HoursAgo, decimal Price)[] prices)
    {
        foreach (var (hoursAgo, price) in prices)
        {
            await ExecuteAsync(FormattableString.Invariant($"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES ({variant}, '{SampleNow.AddHours(-hoursAgo):yyyy-MM-dd HH:00:00}', {price}, 1, 1)"));
        }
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
