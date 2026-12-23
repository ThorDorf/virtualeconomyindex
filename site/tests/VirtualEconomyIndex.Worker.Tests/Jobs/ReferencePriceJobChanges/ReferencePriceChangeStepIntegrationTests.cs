using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJobChanges;

/// <summary>
/// <see cref="ReferencePriceChangeStep"/> inside <c>ReferencePriceJob</c> against MySQL 8.4 with the launch schema and the sample
/// data set (rule 13). The pinned variant (AK-47 Redline, Field-Tested) has price 31.65, 24 hours ago 31.40, 7 days ago 30.10,
/// 30 days ago 33.00, a Steam Community Market volume of 20 in 24 hours, 165 listings, 4 marketplaces and spread 4.3760.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ReferencePriceChangeStepIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    private int pinnedVariant;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        pinnedVariant = (int)await ScalarAsync(
            "SELECT variant.identifier FROM item_variants AS variant INNER JOIN items AS item ON item.identifier = variant.item_identifier "
            + "WHERE item.slug = 'ak-47-redline' AND variant.slug = 'field-tested'");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_pinned_variant_gets_the_three_changes_and_a_liquidity_score_of_70()
    {
        await ExecuteAsync("UPDATE reference_prices SET change_percent_24_hours = NULL, change_percent_7_days = NULL, change_percent_30_days = NULL, liquidity_score = NULL");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Equal(0.7962m, row.Change24Hours);
        Assert.Equal(5.1495m, row.Change7Days);
        Assert.Equal(-4.0909m, row.Change30Days);
        Assert.Equal(70, row.Liquidity);
        Assert.True(await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE price IS NOT NULL AND liquidity_score IS NULL") == 0);
    }

    [Theory]
    [InlineData(10, 4, true)]
    [InlineData(11, 4, false)]
    [InlineData(10, 5, false)]
    public async Task An_item_that_is_rarely_traded_or_on_too_few_marketplaces_has_no_change(int minimumTradedDays, int minimumMarketplaces, bool hasChange)
    {
        await ExecuteAsync($"DELETE FROM source_price_daily WHERE variant_identifier = {pinnedVariant}");
        for (var day = 1; day <= 10; day++)
        {
            await ExecuteAsync($"INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc) VALUES ({pinnedVariant}, 'SampleTrades', '{SampleNow.AddDays(-day):yyyy-MM-dd}', 'average', 30, 'USD', 1, '2027-01-01')");
        }

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null, new()
        {
            ["ReferencePrice:ChangeRules:cs2:MinimumTradedDays"] = minimumTradedDays.ToString(CultureInfo.InvariantCulture),
            ["ReferencePrice:ChangeRules:cs2:MinimumMarketplaces"] = minimumMarketplaces.ToString(CultureInfo.InvariantCulture),
        });

        var row = await ReadPinnedAsync();
        Assert.Equal(hasChange, row.Change24Hours is not null);
        Assert.Equal(hasChange, row.Change7Days is not null);
        Assert.Equal(hasChange, row.Change30Days is not null);
        Assert.Equal(70, row.Liquidity);
    }

    [Fact]
    public async Task Running_the_job_twice_changes_no_row_of_reference_prices()
    {
        var clock = new FakeTimeProvider(SampleNow);
        await RunJobAsync(clock, previousSuccess: null);
        var checksum = await ChecksumAsync("reference_prices");
        var rowCount = await ScalarAsync("SELECT COUNT(*) FROM reference_prices");

        await RunJobAsync(clock, previousSuccess: null);

        Assert.Equal(rowCount, await ScalarAsync("SELECT COUNT(*) FROM reference_prices"));
        Assert.Equal(checksum, await ChecksumAsync("reference_prices"));
    }

    [Fact]
    public async Task Missing_history_gives_null_changes_without_interpolation()
    {
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE variant_identifier = {pinnedVariant} AND bucket_start_utc <= '2026-12-31 12:00:00'");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {pinnedVariant} AND price_date = '2026-12-25'");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Null(row.Change24Hours);
        Assert.Null(row.Change7Days);
        Assert.Equal(-4.0909m, row.Change30Days);
    }

    [Fact]
    public async Task The_24_hour_change_uses_the_newest_hourly_price_at_or_before_24_hours_ago()
    {
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE variant_identifier = {pinnedVariant} AND bucket_start_utc = '2026-12-31 12:00:00'");
        await ExecuteAsync($"UPDATE reference_price_hourly SET price = 30.00 WHERE variant_identifier = {pinnedVariant} AND bucket_start_utc = '2026-12-31 11:00:00'");
        await ExecuteAsync($"UPDATE reference_price_hourly SET price = 99.00 WHERE variant_identifier = {pinnedVariant} AND bucket_start_utc = '2026-12-31 13:00:00'");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        // 31.65 / 30.00 - 1 = 5.5 percent.
        Assert.Equal(5.5000m, (await ReadPinnedAsync()).Change24Hours);
    }

    [Fact]
    public async Task A_variant_without_a_price_gets_null_changes_and_a_null_score()
    {
        await ExecuteAsync($"UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2026-12-01 00:00:00' WHERE variant_identifier = {pinnedVariant}");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        var row = await ReadPinnedAsync();
        Assert.Null(row.Change24Hours);
        Assert.Null(row.Change7Days);
        Assert.Null(row.Change30Days);
        Assert.Null(row.Liquidity);
    }

    [Fact]
    public async Task Volume_is_unavailable_when_no_eligible_marketplace_reports_it_and_the_score_moves_the_weight_to_listings()
    {
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET sales_count_last_24_hours = NULL");

        await RunJobAsync(new FakeTimeProvider(SampleNow), previousSuccess: null);

        Assert.Equal(76, (await ReadPinnedAsync()).Liquidity);
    }

    [Fact]
    public async Task A_run_that_recomputes_nothing_refreshes_every_priced_variant_once_the_refresh_interval_has_passed()
    {
        var clock = new FakeTimeProvider(SampleNow);
        await RunJobAsync(clock, previousSuccess: null);
        await ExecuteAsync("UPDATE reference_prices SET change_percent_7_days = NULL, liquidity_score = NULL");

        clock.Advance(TimeSpan.FromMinutes(5));
        await RunJobAsync(clock, previousSuccess: SampleNow);
        var afterRecentRun = await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE liquidity_score IS NULL");

        clock.Advance(TimeSpan.FromMinutes(60));
        await RunJobAsync(clock, previousSuccess: SampleNow.AddMinutes(5));

        Assert.True(afterRecentRun > 0);
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE price IS NOT NULL AND liquidity_score IS NULL"));
    }

    private async Task RunJobAsync(FakeTimeProvider clock, DateTime? previousSuccess, Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder().AddConfiguration(fixture.SampleConfiguration).AddInMemoryCollection(settings).Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddReferencePriceJob(configuration);
            services.AddReferencePriceChanges(configuration);
            services.AddSingleton<IConfiguration>(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, previousSuccess, null), CancellationToken.None);

        Assert.True(result.IsComplete);
    }

    private async Task<Row> ReadPinnedAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT change_percent_24_hours, change_percent_7_days, change_percent_30_days, liquidity_score "
            + "FROM reference_prices WHERE variant_identifier = @variant";
        command.Parameters.AddWithValue("@variant", pinnedVariant);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return new Row(
            reader.IsDBNull(0) ? null : reader.GetDecimal(0),
            reader.IsDBNull(1) ? null : reader.GetDecimal(1),
            reader.IsDBNull(2) ? null : reader.GetDecimal(2),
            reader.IsDBNull(3) ? null : Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture));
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

    private sealed record Row(decimal? Change24Hours, decimal? Change7Days, decimal? Change30Days, int? Liquidity);
}
