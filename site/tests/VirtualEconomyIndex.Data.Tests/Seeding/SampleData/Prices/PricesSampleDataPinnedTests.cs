using System.Globalization;
using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>The values of the "well-known sample entities" (docs/tasks/DAT-data-platform.md) after the whole seeder ran at 2027-01-01 12:00.</summary>
[Trait("Category", "Integration")]
public sealed class PricesSampleDataPinnedTests : IClassFixture<SeededSampleDatabase>
{
    private static readonly string RedlineVariant = VariantIdentifierSql("ak-47-redline", "field-tested");
    private static readonly string CaseVariant = VariantIdentifierSql("kilowatt-case", "standard");
    private static readonly string KeyVariant = VariantIdentifierSql("kilowatt-case-key", "standard");

    private readonly string connectionString;

    public PricesSampleDataPinnedTests(SeededSampleDatabase database)
    {
        connectionString = database.Container.ConnectionString;
    }

    [Fact]
    public async Task The_pinned_variant_has_the_four_pinned_listing_summaries_confirmed_at_11_55()
    {
        var rows = await RowsAsync(
            connectionString,
            $"""
             SELECT m.slug, s.lowest_price, s.quantity, s.highest_buy_order_price, s.sales_count_last_24_hours, s.last_seen_at_utc
             FROM marketplace_listing_summaries s JOIN marketplaces m ON m.identifier = s.marketplace_identifier
             WHERE s.variant_identifier = {RedlineVariant} ORDER BY m.identifier
             """);

        Assert.Equal(["skinport", "waxpeer", "bitskins", "steam-community-market"], rows.Select(row => (string)row[0]));
        Assert.Equal([31.20m, 30.85m, 32.10m, 35.40m], rows.Select(row => (decimal)row[1]));
        Assert.Equal([12, 5, 8, 140], rows.Select(row => (int)row[2]));
        Assert.Equal([null, null, null, 29.50m], rows.Select(row => row[3] is DBNull ? (decimal?)null : (decimal)row[3]));
        Assert.Equal(20, Convert.ToInt32(rows[3][4], CultureInfo.InvariantCulture));
        Assert.All(rows, row => Assert.Equal(new DateTime(2027, 1, 1, 11, 55, 0), (DateTime)row[5]));
    }

    [Fact]
    public async Task The_pinned_variant_has_the_pinned_reference_price()
    {
        var row = (await RowsAsync(
            connectionString,
            $"""
             SELECT price, lowest_price, highest_price, lowest_marketplace_identifier, marketplace_count, total_quantity, listed_value,
                    spread_percent, liquidity_score, change_percent_24_hours, change_percent_7_days, change_percent_30_days
             FROM reference_prices WHERE variant_identifier = {RedlineVariant}
             """)).Single();

        Assert.Equal(31.65m, (decimal)row[0]);
        Assert.Equal(30.85m, (decimal)row[1]);
        Assert.Equal(35.40m, (decimal)row[2]);
        Assert.Equal(2, Convert.ToInt32(row[3], CultureInfo.InvariantCulture));
        Assert.Equal(4, Convert.ToInt32(row[4], CultureInfo.InvariantCulture));
        Assert.Equal(165, (int)row[5]);
        Assert.Equal(5741.45m, (decimal)row[6]);
        Assert.Equal(4.3760m, (decimal)row[7]);
        Assert.Equal(70, Convert.ToInt32(row[8], CultureInfo.InvariantCulture));
        Assert.Equal(0.7962m, (decimal)row[9]);
        Assert.Equal(5.1495m, (decimal)row[10]);
        Assert.Equal(-4.0909m, (decimal)row[11]);
    }

    [Fact]
    public async Task The_history_points_behind_the_three_changes_are_pinned()
    {
        Assert.Equal(
            31.40m,
            await ScalarAsync<decimal>(
                connectionString,
                $"SELECT price FROM reference_price_hourly WHERE variant_identifier = {RedlineVariant} AND bucket_start_utc = '2026-12-31 12:00:00'"));
        Assert.Equal(
            30.10m,
            await ScalarAsync<decimal>(
                connectionString,
                $"SELECT close_price FROM reference_price_daily WHERE variant_identifier = {RedlineVariant} AND price_date = '2026-12-25'"));
        Assert.Equal(
            33.00m,
            await ScalarAsync<decimal>(
                connectionString,
                $"SELECT close_price FROM reference_price_daily WHERE variant_identifier = {RedlineVariant} AND price_date = '2026-12-02'"));
    }

    [Fact]
    public async Task The_case_and_its_key_have_the_pinned_reference_prices_and_the_case_the_pinned_valuation()
    {
        Assert.Equal(0.90m, await ScalarAsync<decimal>(connectionString, $"SELECT price FROM reference_prices WHERE variant_identifier = {CaseVariant}"));
        Assert.Equal(2.49m, await ScalarAsync<decimal>(connectionString, $"SELECT price FROM reference_prices WHERE variant_identifier = {KeyVariant}"));

        var valuation = (await RowsAsync(
            connectionString,
            $"""
             SELECT v.expected_value, v.opening_cost, v.return_ratio, v.valuation_date
             FROM container_valuation_daily v JOIN containers c ON c.identifier = v.container_identifier JOIN items i ON i.identifier = c.item_identifier
             WHERE i.slug = 'kilowatt-case' ORDER BY v.valuation_date DESC LIMIT 1
             """)).Single();

        Assert.Equal(2.88m, (decimal)valuation[0]);
        Assert.Equal(3.39m, (decimal)valuation[1]);
        Assert.Equal(0.8496m, (decimal)valuation[2]);
        Assert.Equal(new DateTime(2027, 1, 1), (DateTime)valuation[3]);
    }

    [Fact]
    public async Task The_cs2_100_index_has_the_pinned_values_twenty_constituents_and_a_consistent_base()
    {
        var index = (await RowsAsync(
            connectionString,
            "SELECT current_value, previous_close_value, base_value, divisor, identifier FROM indexes WHERE slug = 'cs2-100'")).Single();
        Assert.Equal(1042.37m, (decimal)index[0]);
        Assert.Equal(1038.11m, (decimal)index[1]);
        Assert.Equal(1m, (decimal)index[3]);
        var identifier = Convert.ToInt32(index[4], CultureInfo.InvariantCulture);

        var constituents = await RowsAsync(
            connectionString,
            $"SELECT variant_identifier, weight, units FROM index_constituents WHERE index_identifier = {identifier} AND effective_to_date IS NULL");
        Assert.Equal(20, constituents.Count);
        Assert.All(constituents, row => Assert.Equal(0.05m, (decimal)row[1]));
        var pinned = await ScalarAsync<int>(connectionString, $"SELECT {RedlineVariant}");
        Assert.Contains(constituents, row => (int)row[0] == pinned);

        var dailyValues = await RowsAsync(
            connectionString,
            $"SELECT value, is_final FROM index_values WHERE index_identifier = {identifier} AND granularity = 'Daily' ORDER BY period_start_utc");
        Assert.Equal(120, dailyValues.Count);
        Assert.Equal(1000.00m, (decimal)dailyValues[0][0]);
        Assert.Equal(1038.11m, (decimal)dailyValues[^1][0]);
        Assert.All(dailyValues, row => Assert.True(Convert.ToBoolean(row[1], CultureInfo.InvariantCulture)));

        var hourlyValues = await RowsAsync(
            connectionString,
            $"SELECT value FROM index_values WHERE index_identifier = {identifier} AND granularity = 'Hourly' ORDER BY period_start_utc");
        Assert.Equal(48, hourlyValues.Count);
        Assert.Equal(1042.37m, (decimal)hourlyValues[^1][0]);

        // Units make the index worth its base value at the close of the base date (divisor 1): the open of the day after it.
        var baseWorth = await ScalarAsync<decimal>(
            connectionString,
            $"""
             SELECT SUM(c.units * d.open_price) FROM index_constituents c
             JOIN reference_price_daily d ON d.variant_identifier = c.variant_identifier AND d.price_date = DATE_ADD(c.effective_from_date, INTERVAL 1 DAY)
             WHERE c.index_identifier = {identifier}
             """);
        Assert.InRange(baseWorth, 999.99m, 1000.01m);
    }

    [Fact]
    public async Task The_case_index_has_three_equally_weighted_cases_and_120_daily_values()
    {
        var identifier = await ScalarAsync<int>(connectionString, "SELECT identifier FROM indexes WHERE slug = 'cs2-case-index'");

        Assert.Equal(3, await ScalarAsync<int>(connectionString, $"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {identifier}"));
        Assert.Equal(
            120,
            await ScalarAsync<int>(connectionString, $"SELECT COUNT(*) FROM index_values WHERE index_identifier = {identifier} AND granularity = 'Daily' AND is_final = 1"));
        Assert.Equal(
            await ScalarAsync<decimal>(connectionString, "SELECT current_value FROM indexes WHERE slug = 'cs2-case-index'"),
            await ScalarAsync<decimal>(
                connectionString,
                $"SELECT value FROM index_values WHERE index_identifier = {identifier} AND granularity = 'Hourly' ORDER BY period_start_utc DESC LIMIT 1"));
    }
}
