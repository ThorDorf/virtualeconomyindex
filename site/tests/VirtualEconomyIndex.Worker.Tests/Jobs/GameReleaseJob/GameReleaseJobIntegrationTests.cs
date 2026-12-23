using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.GameReleaseJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.GameReleaseJob;

/// <summary>Old School RuneScape stays hidden until enough items have fresh prices and pages and the known prices are plausible.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameReleaseJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await AddItemAsync(900001, "Dragon bones", 3954);
        await AddItemAsync(900002, "Nature rune", 111);
    }

    public async Task DisposeAsync()
    {
        // The games are kept by the reset.
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'osrs'");
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task The_game_is_shown_once_enough_plausible_prices_are_fresh_and_stays_shown()
    {
        Assert.Equal("osrs: hidden, 2 of 3 items have a page with a fresh price.", await RunAsync(minimumPricedItems: 3));

        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = last_seen_at_utc - INTERVAL 3 HOUR WHERE variant_identifier = 900001");
        Assert.Equal("osrs: hidden, 1 of 2 items have a page with a fresh price.", await RunAsync());
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = last_seen_at_utc + INTERVAL 3 HOUR WHERE variant_identifier = 900001");

        await ExecuteAsync("UPDATE page_index_states SET state = 'Hidden' WHERE identifier = 900001");
        Assert.Equal("osrs: hidden, 1 of 2 items have a page with a fresh price.", await RunAsync());
        await ExecuteAsync("UPDATE page_index_states SET state = 'NoIndex' WHERE identifier = 900001");

        await ExecuteAsync("UPDATE reference_prices SET price = 39.54 WHERE variant_identifier = 900001");
        Assert.Equal("osrs: hidden, the price of Dragon bones is 39.54, expected 500 to 20000.", await RunAsync());
        Assert.Equal(0, await CountAsync("SELECT is_released FROM games WHERE slug = 'osrs'"));

        await ExecuteAsync("UPDATE reference_prices SET price = 3954 WHERE variant_identifier = 900001");
        Assert.Equal("osrs: shown from now on, with 2 priced items.", await RunAsync());
        Assert.Equal(1, await CountAsync("SELECT is_released FROM games WHERE slug = 'osrs'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'home'"));

        await ExecuteAsync("DELETE FROM reference_prices");
        Assert.Equal("osrs: shown.", await RunAsync());
        Assert.Equal(1, await CountAsync("SELECT is_released FROM games WHERE slug = 'osrs'"));
    }

    private async Task<string> RunAsync(int minimumPricedItems = 2)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["GameRelease:Games:osrs:MinimumPricedItems"] = minimumPricedItems.ToString(CultureInfo.InvariantCulture),
                ["GameRelease:Games:osrs:MaximumPriceAgeMinutes"] = "120",
                ["GameRelease:Games:osrs:PlausiblePrices:Dragon bones:Minimum"] = "500",
                ["GameRelease:Games:osrs:PlausiblePrices:Dragon bones:Maximum"] = "20000",
            })
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(NowUtc)));
            services.AddGameReleaseJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "GameReleaseJob");
        return (await job.RunStepAsync(new JobStepContext(1, NowUtc, NowUtc.AddSeconds(45), NowUtc, null, null), CancellationToken.None)).Summary;
    }

    private Task<object?> AddItemAsync(int identifier, string name, int price) => ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"""
        INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            VALUES ({identifier}, 20, 60, '{identifier}', '{name}', '{identifier}', 'Active', '2026-12-01', '2026-12-01');
        INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
            VALUES ({identifier}, 20, {identifier}, 'standard', 'Standard', 1, 'Active', '2026-12-01');
        UPDATE items SET default_variant_identifier = {identifier} WHERE identifier = {identifier};
        INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc)
            VALUES ({identifier}, {price}, 1, 0, 0, '{NowUtc:yyyy-MM-dd HH:mm:ss}', '{NowUtc:yyyy-MM-dd HH:mm:ss}');
        INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, last_changed_at_utc, last_seen_at_utc)
            SELECT {identifier}, MIN(identifier), {price}, '{NowUtc:yyyy-MM-dd HH:mm:ss}', '{NowUtc:yyyy-MM-dd HH:mm:ss}' FROM marketplaces;
        INSERT INTO page_index_states (identifier, created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
            VALUES ({identifier}, '2026-12-01', 'Item', 20, {identifier}, '/osrs/items/{identifier}/', 'NoIndex', 0, 0, '2026-12-01');
        """));

    private async Task<int> CountAsync(string statement) => Convert.ToInt32(await WithCommandAsync(statement, command => command.ExecuteScalarAsync()), CultureInfo.InvariantCulture);

    private Task<object?> ExecuteAsync(string statements) => WithCommandAsync(statements, async command => await command.ExecuteNonQueryAsync());

    private async Task<object?> WithCommandAsync(string statements, Func<MySqlCommand, Task<object?>> run)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statements;
#pragma warning restore CA2100
        return await run(command);
    }
}
