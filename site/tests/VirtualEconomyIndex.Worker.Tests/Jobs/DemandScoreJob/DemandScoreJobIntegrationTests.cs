using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.DemandScoreJob.DemandScoreJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DemandScoreJob;

/// <summary>
/// <c>DemandScoreJob</c> against MySQL 8.4 with the launch schema and the sample data set anchored at 2027-01-01 12:00 (rule 13).
/// Each test starts from a freshly loaded sample data set; the tests add the <c>page_index_states</c> rows that
/// <c>IndexStateEvaluationJob</c> would add.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DemandScoreJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;
    private static readonly decimal[] AllCloses = [100m, 5m, 10m, 1m];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await CreatePageRowsAsync();
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_changes_no_row_the_second_time()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow));
        var checksum = await ChecksumAsync("page_index_states");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(30)));

        Assert.Equal(checksum, await ChecksumAsync("page_index_states"));
    }

    [Fact]
    public async Task Item_variant_and_container_pages_get_a_score_between_zero_and_one_and_a_priority_from_it()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow));

        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type IN ('Item', 'Variant', 'Container') AND demand_score IS NULL"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE demand_score < 0 OR demand_score > 1"));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM page_index_states WHERE page_type IN ('Item', 'Variant', 'Container') "
            + "AND release_priority <> CASE page_type WHEN 'Container' THEN 8 WHEN 'Item' THEN 3 ELSE 1 END * 1000000 + ROUND(demand_score * 1000000)"));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM page_index_states WHERE page_type IN ('Item', 'Variant', 'Container') AND demand_score_calculated_at_utc <> '2027-01-01 00:00:00'"));
        Assert.True(await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Container'") > 0);
        Assert.True(await ScalarAsync("SELECT MIN(release_priority) FROM page_index_states WHERE page_type = 'Container'")
            > await ScalarAsync("SELECT MAX(release_priority) FROM page_index_states WHERE page_type = 'Item'"));
    }

    [Fact]
    public async Task Other_page_types_get_their_tier_and_pages_of_no_game_are_reached()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow));

        Assert.Equal(7_000_000, await ScalarAsync("SELECT release_priority FROM page_index_states WHERE page_type = 'Collection' LIMIT 1"));
        Assert.Equal(5_000_000, await ScalarAsync("SELECT release_priority FROM page_index_states WHERE page_type = 'Marketplace' AND game_identifier IS NULL LIMIT 1"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type IN ('Collection', 'Marketplace') AND demand_score IS NOT NULL"));
        Assert.Equal(123, await ScalarAsync("SELECT release_priority FROM page_index_states WHERE page_type = 'Static'"));
    }

    [Fact]
    public async Task The_sales_count_is_the_volume_when_a_marketplace_reports_it()
    {
        var variant = await ScalarAsync("SELECT MIN(variant_identifier) FROM marketplace_listing_summaries");
        await ExecuteAsync("DELETE FROM source_sales_statistics");
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = NULL");
        await ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = 700 WHERE variant_identifier = {variant}"));

        var inputs = await ReadInputsAsync();

        Assert.False(inputs.UsedObservationProxy);
        Assert.Equal(await ScalarAsync(string.Create(CultureInfo.InvariantCulture, $"SELECT SUM(sales_count_last_24_hours) FROM marketplace_listing_summaries WHERE variant_identifier = {variant}")),
            (long)inputs.Variants.Single(input => input.VariantIdentifier == variant).TradingVolume);
        Assert.Equal(
            await ScalarAsync(string.Create(CultureInfo.InvariantCulture, $"SELECT SUM(quantity) FROM marketplace_listing_summaries WHERE variant_identifier = {variant}")),
            (long)inputs.Variants.Single(input => input.VariantIdentifier == variant).ListingCount);
    }

    [Fact]
    public async Task The_sales_a_source_reports_for_the_window_are_the_volume_before_the_daily_sales_of_a_marketplace()
    {
        var variant = await ScalarAsync("SELECT MIN(variant_identifier) FROM marketplace_listing_summaries");
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = 700");
        await ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO source_sales_statistics (variant_identifier, source_name, window_days, volume, currency_code, observed_at_utc) VALUES ({variant}, 'Stub', 30, 41, 'USD', '2027-01-01'), ({variant}, 'Stub', 7, 12, 'USD', '2027-01-01')"));

        var inputs = await ReadInputsAsync();

        Assert.False(inputs.UsedObservationProxy);
        Assert.Equal(41m, inputs.Variants.Single(input => input.VariantIdentifier == variant).TradingVolume);
    }

    [Fact]
    public async Task Without_any_sales_count_the_daily_observation_counts_of_the_window_are_the_proxy()
    {
        var variant = await ScalarAsync("SELECT MIN(variant_identifier) FROM price_rollups_daily");
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = NULL");
        await ExecuteAsync("DELETE FROM source_sales_statistics");
        await ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE price_rollups_daily SET observation_count = 3 WHERE variant_identifier = {variant}"));

        var inputs = await ReadInputsAsync();

        Assert.True(inputs.UsedObservationProxy);
        var expected = await ScalarAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"SELECT SUM(observation_count) FROM price_rollups_daily WHERE variant_identifier = {variant} AND bucket_date > '2026-12-02' AND bucket_date <= '2027-01-01'"));
        Assert.True(expected > 0);
        Assert.Equal(expected, (long)inputs.Variants.Single(input => input.VariantIdentifier == variant).TradingVolume);
    }

    [Theory]
    [InlineData(3, 10)] // odd: the middle close of 5, 10, 100
    [InlineData(4, 7.5)] // even: the mean of the two middle closes
    public async Task The_median_price_is_the_median_close_of_the_window(int closeCount, double expected)
    {
        var variant = await ScalarAsync("SELECT MIN(variant_identifier) FROM reference_price_daily WHERE price_date > '2026-12-02'");
        var closes = AllCloses.Take(closeCount).ToArray();
        var dates = new List<string>();
        await using (var connection = fixture.CreateBulkConnection())
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statement built from constants.
            command.CommandText = string.Create(
                CultureInfo.InvariantCulture,
                $"SELECT DATE_FORMAT(price_date, '%Y-%m-%d') FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date > '2026-12-02' ORDER BY price_date LIMIT {closeCount}");
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                dates.Add(reader.GetString(0));
            }
        }

        Assert.Equal(closeCount, dates.Count);
        await ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date > '2026-12-02' AND price_date > '{dates[^1]}'"));
        for (var index = 0; index < closeCount; index++)
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"UPDATE reference_price_daily SET close_price = {closes[index]} WHERE variant_identifier = {variant} AND price_date = '{dates[index]}'"));
        }

        var inputs = await ReadInputsAsync();

        Assert.Equal((decimal)expected, inputs.Variants.Single(input => input.VariantIdentifier == variant).MedianPrice);
    }

    [Fact]
    public async Task A_recent_item_scores_higher_than_the_same_item_released_long_ago()
    {
        var item = await ScalarAsync("SELECT item_identifier FROM item_variants ORDER BY identifier LIMIT 1");
        await ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE items SET released_on = '2020-01-01' WHERE identifier = {item}"));
        await RunJobAsync(new FakeTimeProvider(SampleNow));
        var old = await ItemScoreAsync(item);

        await ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"UPDATE items SET released_on = '2026-10-03' WHERE identifier = {item}"));
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(1)));

        Assert.Equal(old + 0.15m, await ItemScoreAsync(item));
    }

    private async Task<DemandScoreGameInputs> ReadInputsAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.DemandScoreJob.json"), optional: false)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddDemandScoreJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IDemandScoreStore>();
        var game = (await store.GetGameIdentifiersAsync(CancellationToken.None))[0];
        return await store.ReadInputsAsync(game, new DateOnly(2027, 1, 1), 30, CancellationToken.None);
    }

    private async Task<decimal> ItemScoreAsync(long item) => await DecimalAsync(string.Create(
        CultureInfo.InvariantCulture, $"SELECT demand_score FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = {item}"));

    private async Task CreatePageRowsAsync()
    {
        const string columns = "created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc";
        await ExecuteAsync(
            $"INSERT INTO page_index_states ({columns}) SELECT '2027-01-01 00:00:00', 'Item', item.game_identifier, item.identifier, CONCAT('/item/', item.identifier, '/'), 'Hidden', 0, 0, '2027-01-01 00:00:00' "
            + "FROM items AS item WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier)");
        await ExecuteAsync(
            $"INSERT INTO page_index_states ({columns}) SELECT '2027-01-01 00:00:00', 'Variant', variant.game_identifier, variant.identifier, CONCAT('/variant/', variant.identifier, '/'), 'Hidden', 0, 0, '2027-01-01 00:00:00' "
            + "FROM item_variants AS variant WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = variant.item_identifier)");
        await ExecuteAsync(
            $"INSERT INTO page_index_states ({columns}) SELECT '2027-01-01 00:00:00', 'Container', item.game_identifier, container.identifier, CONCAT('/container/', container.identifier, '/'), 'Hidden', 0, 0, '2027-01-01 00:00:00' "
            + "FROM containers AS container JOIN items AS item ON item.identifier = container.item_identifier");
        await ExecuteAsync(
            $"INSERT INTO page_index_states ({columns}) SELECT '2027-01-01 00:00:00', 'Collection', collection.game_identifier, collection.identifier, CONCAT('/collection/', collection.identifier, '/'), 'Hidden', 0, 0, '2027-01-01 00:00:00' "
            + "FROM collections AS collection");
        await ExecuteAsync(
            $"INSERT INTO page_index_states ({columns}) VALUES ('2027-01-01 00:00:00', 'Marketplace', NULL, 1, '/marketplace/1/', 'Hidden', 0, 0, '2027-01-01 00:00:00'), "
            + "('2027-01-01 00:00:00', 'Static', NULL, NULL, '/static/', 'Hidden', 0, 123, '2027-01-01 00:00:00')");
    }

    private async Task RunJobAsync(FakeTimeProvider clock)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.DemandScoreJob.json"), optional: false)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddDemandScoreJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete, result.Summary);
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
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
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
        Assert.True(await reader.ReadAsync());
        return reader.GetInt64(1);
    }
}
