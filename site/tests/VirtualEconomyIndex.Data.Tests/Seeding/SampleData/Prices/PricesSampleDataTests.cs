using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Domain.Pricing;
using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>Coverage, row counts and consistency of the price part, after the whole seeder ran at 2027-01-01 12:00.</summary>
[Trait("Category", "Integration")]
public sealed class PricesSampleDataTests : IClassFixture<SeededSampleDatabase>
{
    private readonly string connectionString;

    public PricesSampleDataTests(SeededSampleDatabase database)
    {
        connectionString = database.Container.ConnectionString;
    }

    [Fact]
    public async Task Ninety_percent_of_the_pairs_of_the_fully_listed_items_have_a_summary()
    {
        var eligiblePairs = SampleCatalogue.Items
            .Where(item => item.Coverage == SampleMarketplaceCoverage.AllMarketplaces)
            .Sum(item => SampleCatalogue.GetVariants(item).Count) * SampleCatalogue.Marketplaces.Count;
        var summaries = await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM marketplace_listing_summaries");
        var stickerSummaries = SampleCatalogue.Items.Count(item => item.Coverage == SampleMarketplaceCoverage.SkinportOnly);

        var share = (summaries - stickerSummaries) / (double)eligiblePairs;
        Assert.InRange(share, 0.88, 0.96);
    }

    [Fact]
    public async Task The_sticker_has_exactly_one_summary_and_the_charm_and_the_second_key_have_none()
    {
        Assert.Equal(
            1,
            await ScalarAsync<int>(
                connectionString,
                "SELECT COUNT(*) FROM marketplace_listing_summaries s JOIN item_variants v ON v.identifier = s.variant_identifier JOIN items i ON i.identifier = v.item_identifier WHERE i.slug = 'sticker-crown-foil'"));
        Assert.Equal(
            0,
            await ScalarAsync<int>(
                connectionString,
                "SELECT COUNT(*) FROM reference_prices r JOIN item_variants v ON v.identifier = r.variant_identifier JOIN items i ON i.identifier = v.item_identifier WHERE i.slug IN ('charm-lil-ava', 'charm-lil-cap-gun', 'operation-phoenix-case-key')"));
        Assert.Equal(
            0,
            await ScalarAsync<int>(
                connectionString,
                "SELECT COUNT(*) FROM marketplace_listing_summaries s JOIN item_variants v ON v.identifier = s.variant_identifier JOIN items i ON i.identifier = v.item_identifier WHERE i.slug IN ('charm-lil-ava', 'charm-lil-cap-gun', 'operation-phoenix-case-key')"));
    }

    [Fact]
    public async Task Every_table_has_the_row_count_of_the_task()
    {
        var summaries = await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM marketplace_listing_summaries");
        var priced = await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM reference_prices");

        Assert.Equal(await ScalarAsync<int>(connectionString, "SELECT COUNT(DISTINCT variant_identifier) FROM marketplace_listing_summaries"), priced);
        Assert.Equal(120 * summaries, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM price_rollups_daily"));
        Assert.Equal(168 * summaries, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM price_rollups_hourly"));
        Assert.Equal(120 * priced, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM reference_price_daily"));
        Assert.Equal(168 * priced, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM reference_price_hourly"));
        Assert.Equal(96 * summaries, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM price_observations"));
        Assert.Equal(7 * 120, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM exchange_rates"));
        Assert.Equal(60, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM movers_snapshots"));
        Assert.Equal(3 * 90, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM container_valuation_daily"));
        Assert.Equal(120, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM market_capitalisation_snapshots WHERE is_daily_close = 1"));
        Assert.Equal(166, await ScalarAsync<int>(connectionString, "SELECT COUNT(*) FROM market_capitalisation_snapshots"));
    }

    [Fact]
    public async Task The_dollar_rate_is_exactly_one_and_every_rate_has_a_history_of_120_days()
    {
        Assert.Equal(
            120,
            await ScalarAsync<int>(
                connectionString,
                "SELECT COUNT(*) FROM exchange_rates r JOIN currencies c ON c.identifier = r.currency_identifier WHERE c.code = 'USD' AND r.units_per_united_states_dollar = 1"));
        Assert.Equal(
            0.92m,
            await ScalarAsync<decimal>(
                connectionString,
                "SELECT r.units_per_united_states_dollar FROM exchange_rates r JOIN currencies c ON c.identifier = r.currency_identifier WHERE c.code = 'EUR' AND r.rate_date = '2027-01-01'"));
    }

    [Fact]
    public async Task Movers_have_ten_gainers_and_ten_losers_per_window()
    {
        var rows = await RowsAsync(
            connectionString,
            "SELECT window_key, direction, COUNT(*) FROM movers_snapshots GROUP BY window_key, direction");

        Assert.Equal(6, rows.Count);
        Assert.All(rows, row => Assert.Equal(10L, Convert.ToInt64(row[2], System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(
            ["24-hours", "30-days", "7-days"],
            rows.Select(row => (string)row[0]).Distinct().Order());
    }

    [Fact]
    public async Task Every_reference_price_equals_the_calculator_applied_to_the_summaries_of_the_variant()
    {
        var summaries = (await RowsAsync(
            connectionString,
            "SELECT variant_identifier, marketplace_identifier, lowest_price, quantity, last_seen_at_utc FROM marketplace_listing_summaries"))
            .GroupBy(row => (int)row[0])
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => new MarketplaceAsk(
                    Convert.ToInt16(row[1], System.Globalization.CultureInfo.InvariantCulture),
                    (decimal)row[2],
                    (int)row[3],
                    DateTime.SpecifyKind((DateTime)row[4], DateTimeKind.Utc),
                    true)).ToList());
        var references = await RowsAsync(
            connectionString,
            "SELECT variant_identifier, price, lowest_price, highest_price, marketplace_count, total_quantity, listed_value FROM reference_prices");

        Assert.NotEmpty(references);
        foreach (var reference in references)
        {
            var expected = ReferencePriceCalculator.Calculate(
                summaries[(int)reference[0]],
                PricesSampleSettings.ReferencePriceRule,
                SampleDataTestHost.SampleTimeUtc,
                null);

            Assert.Equal(expected.Price, (decimal)reference[1]);
            Assert.Equal(expected.LowestPrice, (decimal)reference[2]);
            Assert.Equal(expected.HighestPrice, (decimal)reference[3]);
            Assert.Equal(expected.MarketplaceCount, Convert.ToInt32(reference[4], System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(expected.TotalQuantity, (int)reference[5]);
            Assert.Equal(expected.ListedValue, (decimal)reference[6]);
        }
    }

    [Fact]
    public async Task The_history_moves_at_most_two_percent_a_day_for_unpinned_variants()
    {
        var rows = await RowsAsync(
            connectionString,
            $"""
             SELECT d.price_date, d.close_price FROM reference_price_daily d
             WHERE d.variant_identifier = {VariantIdentifierSql("ak-47-vulcan", "field-tested")} ORDER BY d.price_date
             """);

        Assert.Equal(120, rows.Count);
        for (var position = 1; position < rows.Count; position++)
        {
            var previous = (decimal)rows[position - 1][1];
            var current = (decimal)rows[position][1];
            Assert.InRange(Math.Abs((current / previous) - 1m), 0m, 0.0201m);
        }
    }

    [Fact]
    public async Task The_part_that_ran_is_registered_in_the_data_assembly_after_the_catalogue()
    {
        await using var services = SampleDataTestHost.Create(connectionString);
        await using var scope = services.CreateAsyncScope();

        var orders = scope.ServiceProvider.GetServices<ISampleDataPart>().Select(part => part.Order).Order().ToList();

        Assert.Contains(100, orders);
        Assert.Contains(200, orders);
        Assert.True(orders.IndexOf(100) < orders.IndexOf(200));
    }
}
