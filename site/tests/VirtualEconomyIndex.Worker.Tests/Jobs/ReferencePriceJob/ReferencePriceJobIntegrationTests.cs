using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob;

/// <summary>
/// <c>ReferencePriceJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The pinned variant
/// (AK-47 Redline, Field-Tested) has asks Skinport 31.20 (12), Waxpeer 30.85 (5), BitSkins 32.10 (8) and Steam Community
/// Market 35.40 (140, highest buy order 29.50), all seen at 11:55. Marketplace identifiers: Skinport 1, Waxpeer 2, BitSkins 3,
/// Steam Community Market 4. Each test starts from a freshly loaded sample data set.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ReferencePriceJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const short Steam = 4;
    private const short Skinport = 1;
    private const short BitSkins = 3;
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    private int pinnedVariant;
    private int pinnedItem;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        pinnedVariant = (int)await ScalarAsync(
            "SELECT variant.identifier FROM item_variants AS variant INNER JOIN items AS item ON item.identifier = variant.item_identifier "
            + "WHERE item.slug = 'ak-47-redline' AND variant.slug = 'field-tested'");
        pinnedItem = (int)await ScalarAsync($"SELECT item_identifier FROM item_variants WHERE identifier = {pinnedVariant}");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        var clock = new FakeTimeProvider(SampleNow);
        await RunJobAsync(clock, previousSuccess: null);
        var rowCount = await ScalarAsync("SELECT COUNT(*) FROM reference_prices");
        var checksum = await ChecksumAsync("reference_prices");

        await RunJobAsync(clock, previousSuccess: null);

        Assert.True(rowCount > 0);
        Assert.Equal(rowCount, await ScalarAsync("SELECT COUNT(*) FROM reference_prices"));
        Assert.Equal(checksum, await ChecksumAsync("reference_prices"));
    }

    [Fact]
    public async Task An_unchanged_summary_set_changes_no_price_changed_time_and_writes_no_event()
    {
        var clock = new FakeTimeProvider(SampleNow);
        await RunJobAsync(clock, previousSuccess: null);
        var changedTimes = await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE price_changed_at_utc = '2027-01-01 12:00:00'");
        var changedTimeSum = await ScalarAsync("SELECT SUM(UNIX_TIMESTAMP(price_changed_at_utc)) FROM reference_prices");
        var eventCount = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        clock.Advance(TimeSpan.FromMinutes(5));
        var changedRun = await RunJobAsync(clock, previousSuccess: SampleNow);
        clock.Advance(TimeSpan.FromMinutes(30));
        var fullRun = await RunJobAsync(clock, previousSuccess: SampleNow.AddMinutes(5));

        Assert.Contains("(changed run)", changedRun.Summary, StringComparison.Ordinal);
        Assert.Contains("(full run)", fullRun.Summary, StringComparison.Ordinal);
        Assert.Contains("0 prices changed", fullRun.Summary, StringComparison.Ordinal);
        Assert.Equal(changedTimes, await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE price_changed_at_utc = '2027-01-01 12:00:00'"));
        Assert.Equal(changedTimeSum, await ScalarAsync("SELECT SUM(UNIX_TIMESTAMP(price_changed_at_utc)) FROM reference_prices"));
        Assert.Equal(eventCount, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(DISTINCT calculated_at_utc) FROM reference_prices WHERE calculated_at_utc = '2027-01-01 12:35:00'"));
    }

    [Fact]
    public async Task The_pinned_variant_gets_the_median_of_four_marketplaces_with_steam_displayed()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(new Row(31.65m, 30.85m, 35.40m, 2, 4, 4.3760m, 165, 5741.45m), await ReadPinnedAsync());
    }

    [Fact]
    public async Task Steam_is_not_counted_when_it_is_not_displayed_and_the_pinned_variant_gives_31_20_from_3_marketplaces()
    {
        await ExecuteAsync($"UPDATE marketplaces SET is_displayed = 0 WHERE identifier = {Steam}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(new Row(31.20m, 30.85m, 32.10m, 2, 3, null, 25, 785.45m), await ReadPinnedAsync());
    }

    [Fact]
    public async Task A_marketplace_that_does_not_count_in_the_reference_price_is_ignored()
    {
        await ExecuteAsync($"UPDATE marketplaces SET includes_in_reference_price = 0 WHERE identifier = {Steam}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(31.20m, (await ReadPinnedAsync()).Price);
    }

    [Theory]
    [InlineData("InGameExchange", null, 1)]
    [InlineData("InGameExchange", "cs2", 0)]
    [InlineData("PeerToPeer", null, 0)]
    public async Task Only_an_exchange_with_an_official_price_sets_a_price_alone_that_is_far_above_the_last_close(string marketplaceType, string? comparedGame, long expectedCount)
    {
        await ExecuteAsync($"UPDATE marketplaces SET marketplace_type = '{marketplaceType}' WHERE identifier = {Skinport}");
        await ExecuteAsync($"DELETE FROM marketplace_listing_summaries WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier <> {Skinport}");
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET lowest_price = 900 WHERE variant_identifier = {pinnedVariant}");
        await StandingAskAsync(900m, "2027-01-01 11:00:00");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null, comparedGame: comparedGame);

        Assert.Equal(expectedCount, await ScalarAsync($"SELECT COUNT(*) FROM reference_prices WHERE variant_identifier = {pinnedVariant} AND price = 900"));
    }

    [Theory]
    [InlineData(400, 1)]
    [InlineData(500, 1)]
    [InlineData(100, 0)]
    public async Task In_a_compared_game_a_lone_ask_may_be_twice_what_the_item_was_lately_sold_for(int tradePrice, long expectedCount)
    {
        await ExecuteAsync($"UPDATE marketplaces SET marketplace_type = 'InGameExchange' WHERE identifier = {Skinport}");
        await ExecuteAsync($"DELETE FROM marketplace_listing_summaries WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier <> {Skinport}");
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET lowest_price = 800 WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync(
            "INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) "
            + $"VALUES ({pinnedVariant}, 'Trades', '2026-12-30', 'AverageSale', {tradePrice}, 'USD', 5, '2027-01-01')");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null, comparedGame: "cs2");

        Assert.Equal(expectedCount, await ScalarAsync($"SELECT COUNT(*) FROM reference_prices WHERE variant_identifier = {pinnedVariant} AND price = 800"));
    }

    [Theory]
    [InlineData("2026-12-31 11:00:00", 31.65)]
    [InlineData("2026-12-31 09:00:00", 31.20)]
    public async Task A_price_a_player_reported_too_long_ago_does_not_count(string reportedAtUtc, decimal expectedPrice)
    {
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET reported_at_utc = '{reportedAtUtc}' WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier = {Steam}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(expectedPrice, (await ReadPinnedAsync()).Price);
    }

    [Fact]
    public async Task A_jump_on_one_marketplace_waits_for_a_second_reading_and_the_last_good_price_stays()
    {
        await ExecuteAsync($"DELETE FROM marketplace_listing_summaries WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier <> {Skinport}");
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET lowest_price = 3 WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync($"UPDATE reference_prices SET price = 31.65 WHERE variant_identifier = {pinnedVariant}");
        await StandingAskAsync(3m, "2027-01-01 11:50:00");
        var clock = new FakeTimeProvider(SampleNow);

        await RunJobAsync(clock, previousSuccess: null);

        Assert.Equal(31.65m, (await ReadPinnedAsync()).Price);

        clock.Advance(TimeSpan.FromMinutes(30));
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2027-01-01 12:25:00' WHERE variant_identifier = {pinnedVariant}");
        await RunJobAsync(clock, previousSuccess: null);

        Assert.Equal(3m, (await ReadPinnedAsync()).Price);
    }

    [Fact]
    public async Task A_very_high_price_of_one_offer_counts_only_with_sales_near_it()
    {
        await ExecuteAsync($"DELETE FROM marketplace_listing_summaries WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier <> {Skinport}");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync($"DELETE FROM reference_prices WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET lowest_price = 100000 WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync($"UPDATE item_variants SET market_hash_name = NULL WHERE identifier = {pinnedVariant}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Null((await ReadPinnedAsync()).Price);

        await ExecuteAsync(
            "INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) "
            + $"VALUES ({pinnedVariant}, 'Evidence', '2026-12-01', 'AverageSale', 60000, 'USD', 1, '2026-12-02 00:00:00')");
        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(100000m, (await ReadPinnedAsync()).Price);
    }

    [Fact]
    public async Task A_hidden_marketplace_is_ignored()
    {
        await ExecuteAsync($"UPDATE marketplaces SET is_displayed = 0 WHERE identifier = {Skinport}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Equal(32.10m, row.Price);
        Assert.Equal(3, row.MarketplaceCount);
        Assert.Equal(153, row.TotalQuantity);
    }

    [Fact]
    public async Task A_stale_summary_is_ignored()
    {
        await ExecuteAsync(
            $"UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2027-01-01 05:59:00' "
            + $"WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier = {Steam}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Equal(31.20m, row.Price);
        Assert.Equal(3, row.MarketplaceCount);
    }

    [Fact]
    public async Task An_ask_two_and_a_half_times_the_median_is_excluded_and_not_counted()
    {
        await ExecuteAsync(
            $"UPDATE marketplace_listing_summaries SET lowest_price = 78.00 "
            + $"WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier = {BitSkins}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Equal(31.20m, row.Price);
        Assert.Equal(3, row.MarketplaceCount);
        Assert.Equal(35.40m, row.HighestPrice);
        Assert.Equal(157, row.TotalQuantity);
    }

    [Fact]
    public async Task No_asks_give_a_null_price_and_zero_counts_and_the_row_stays()
    {
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET lowest_price = NULL, quantity = 0 WHERE variant_identifier = {pinnedVariant}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(new Row(null, null, null, null, 0, null, 0, 0m), await ReadPinnedAsync());
    }

    [Fact]
    public async Task One_changed_price_writes_one_item_tag_and_moves_its_price_changed_time()
    {
        var clock = new FakeTimeProvider(SampleNow);
        await RunJobAsync(clock, previousSuccess: null);
        var eventsBefore = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        clock.Advance(TimeSpan.FromMinutes(5));
        await ExecuteAsync(
            $"UPDATE marketplace_listing_summaries SET lowest_price = 31.00, last_changed_at_utc = '2027-01-01 12:04:00', last_seen_at_utc = '2027-01-01 12:04:00' "
            + $"WHERE variant_identifier = {pinnedVariant} AND marketplace_identifier = {Skinport}");
        var result = await RunJobAsync(clock, previousSuccess: SampleNow);

        Assert.Contains("1 prices changed", result.Summary, StringComparison.Ordinal);
        Assert.Equal(31.55m, (await ReadPinnedAsync()).Price);
        Assert.Equal(
            1,
            await ScalarAsync($"SELECT COUNT(*) FROM reference_prices WHERE variant_identifier = {pinnedVariant} AND price_changed_at_utc = '2027-01-01 12:05:00'"));
        Assert.Equal(eventsBefore + 1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
        Assert.Equal(
            1,
            await ScalarAsync(
                $"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'item:{pinnedItem}' AND purges_edge = 0 AND created_at_utc = '2027-01-01 12:05:00'"));
    }

    [Fact]
    public async Task More_changed_items_than_the_maximum_write_one_prices_tag_per_game()
    {
        await ExecuteAsync("UPDATE reference_prices SET price = price + 1 WHERE price IS NOT NULL");
        var changedItems = await ScalarAsync(
            "SELECT COUNT(DISTINCT variant.item_identifier) FROM reference_prices AS current_price "
            + "INNER JOIN item_variants AS variant ON variant.identifier = current_price.variant_identifier WHERE current_price.price IS NOT NULL");
        Assert.True(changedItems > 3);

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null, maximumItemTags: 3);

        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag LIKE 'item:%'"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag LIKE 'prices:%'"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'prices:1' AND purges_edge = 0"));
    }

    private async Task<JobStepResult> RunJobAsync(FakeTimeProvider clock, DateTime? previousSuccess, int? maximumItemTags = null, string? comparedGame = null)
    {
        var overrides = new Dictionary<string, string?> { ["PriceEvidence:Games:cs2:EvidenceNeededAbove"] = "5000" };
        if (maximumItemTags is { } maximum)
        {
            overrides["Caching:MaximumItemTagsPerRun"] = maximum.ToString(CultureInfo.InvariantCulture);
        }

        if (comparedGame is not null)
        {
            overrides["ReferencePrice:GamesComparedWithDailyClose:0"] = comparedGame;
        }

        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(overrides)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddReferencePriceJob(configuration);
            services.AddSingleton<IConfiguration>(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, previousSuccess, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        return result;
    }

    /// <summary>Leaves one observation of the pinned variant: this ask on Skinport, first seen at that time.</summary>
    private async Task StandingAskAsync(decimal price, string observedAtUtc)
    {
        await ExecuteAsync($"DELETE FROM price_observations WHERE variant_identifier = {pinnedVariant}");
        await ExecuteAsync(
            "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) "
            + string.Create(CultureInfo.InvariantCulture, $"VALUES ({pinnedVariant}, {Skinport}, '{observedAtUtc}', {price}, 12)"));
    }

    private async Task<Row> ReadPinnedAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT price, lowest_price, highest_price, lowest_marketplace_identifier, marketplace_count, spread_percent, total_quantity, listed_value "
            + "FROM reference_prices WHERE variant_identifier = @variant";
        command.Parameters.AddWithValue("@variant", pinnedVariant);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new Row(
            reader.IsDBNull(0) ? null : reader.GetDecimal(0),
            reader.IsDBNull(1) ? null : reader.GetDecimal(1),
            reader.IsDBNull(2) ? null : reader.GetDecimal(2),
            reader.IsDBNull(3) ? null : reader.GetInt16(3),
            Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture),
            reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            reader.GetInt32(6),
            reader.GetDecimal(7));
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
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

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private sealed record Row(
        decimal? Price,
        decimal? LowestPrice,
        decimal? HighestPrice,
        short? LowestMarketplaceIdentifier,
        int MarketplaceCount,
        decimal? SpreadPercent,
        int TotalQuantity,
        decimal ListedValue);
}
