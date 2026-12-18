using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class AccountsSampleDataTests : IClassFixture<SeededSampleDatabase>
{
    private readonly SeededSampleDatabase database;

    public AccountsSampleDataTests(SeededSampleDatabase database)
    {
        this.database = database;
    }

    private Task<long> CountAsync(string sql) => ScalarAsync<long>(database.Container.ConnectionString, sql);

    [Fact]
    public async Task The_two_users_and_the_plus_entitlement_exist()
    {
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM users"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM users WHERE identifier = 1 AND email = 'free@example.test' AND normalized_user_name = 'FREE@EXAMPLE.TEST' AND normalized_email = 'FREE@EXAMPLE.TEST'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM users WHERE identifier = 2 AND email = 'plus@example.test' AND normalized_user_name = 'PLUS@EXAMPLE.TEST'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM entitlements"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM entitlements WHERE user_identifier = 2 AND plan_name = 'Plus'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM notification_channels"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM notification_channels WHERE user_identifier = 2 AND channel_type = 'Telegram' AND is_verified = 1"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM notification_channels WHERE channel_type = 'Email'"));
    }

    [Fact]
    public async Task The_default_watchlist_has_an_item_a_variant_and_an_index_entry()
    {
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM watchlists WHERE user_identifier = 1 AND is_default = 1"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM watchlist_items"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM watchlist_items w JOIN items i ON i.identifier = w.item_identifier WHERE i.slug = 'ak-47-redline'"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM watchlist_items w JOIN item_variants v ON v.identifier = w.variant_identifier "
            + "WHERE v.slug = 'field-tested' AND v.item_identifier = (SELECT identifier FROM items WHERE slug = 'ak-47-redline') AND w.value_when_added = 30.00"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM watchlist_items w JOIN indexes i ON i.identifier = w.index_identifier WHERE i.slug = 'cs2-100' AND w.value_when_added = 1000.00"));
    }

    [Fact]
    public async Task The_alerts_events_and_outbox_rows_are_linked()
    {
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM alerts"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM alerts WHERE user_identifier = 1 AND is_repeating = 0 AND price_basis = 'ReferencePrice' AND condition_type = 'PriceBelow' AND threshold_value = 30.00"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM alerts WHERE user_identifier = 2 AND is_repeating = 1 AND price_basis = 'LowestAsk' AND condition_type = 'PriceAbove' AND threshold_value = 35.00"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM alert_notification_channels WHERE alert_identifier = 1"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM alert_notification_channels WHERE alert_identifier = 2"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM alert_events WHERE alert_identifier = 2 AND notification_outbox_identifier IS NOT NULL"));
        Assert.Equal(2, await CountAsync(
            "SELECT COUNT(*) FROM notification_outbox o JOIN alert_events e ON e.alert_identifier = 2 "
            + "WHERE o.deduplication_key LIKE CONCAT('alert:2:', DATE_FORMAT(e.trigger_bucket_utc, '%Y-%m-%dT%H:%i'), ':%')"));
    }

    [Fact]
    public async Task The_portfolio_shares_its_value_card_under_the_well_known_token()
    {
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM portfolios"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM portfolios WHERE user_identifier = 1 AND is_share_enabled = 1 AND share_token = 'SampleShareToken000001' AND CHAR_LENGTH(share_token) = 22"));
        Assert.Equal(5, await CountAsync("SELECT COUNT(*) FROM portfolio_holdings WHERE source_name = 'Manual'"));
        Assert.Equal(30, await CountAsync("SELECT COUNT(*) FROM portfolio_valuation_daily"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM portfolios WHERE JSON_EXTRACT(share_card_snapshot, '$.totalValue') = 123.45 "
            + "AND JSON_EXTRACT(share_card_snapshot, '$.itemCount') = 5 AND JSON_UNQUOTE(JSON_EXTRACT(share_card_snapshot, '$.snapshotDate')) = '2027-01-01' "
            + "AND JSON_TYPE(JSON_EXTRACT(share_card_snapshot, '$.steamName')) = 'NULL'"));
    }

    [Fact]
    public async Task The_inventory_import_newsletter_rows_and_counters_exist()
    {
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM inventory_imports WHERE status = 'Done' AND user_identifier IS NULL AND result_token = 'SampleResultToken00001' "
            + "AND JSON_LENGTH(result) = 4 AND expires_at_utc = TIMESTAMPADD(HOUR, 24, requested_at_utc) AND requested_at_utc = '2027-01-01 12:00:00'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM newsletter_subscriptions WHERE status = 'Confirmed' AND list_name = 'Weekly'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM newsletter_subscriptions WHERE status = 'PendingConfirmation' AND list_name = 'Weekly'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM api_keys"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM export_usage_counters WHERE user_identifier = 2 AND csv_export_count = 3 AND usage_date = '2027-01-01'"));
        Assert.Equal(5, await CountAsync("SELECT COUNT(*) FROM affiliate_clicks"));
    }

    [Theory]
    [InlineData("release_cohorts")]
    [InlineData("page_index_states")]
    [InlineData("search_documents")]
    [InlineData("content_pages")]
    [InlineData("url_redirects")]
    [InlineData("game_updates")]
    [InlineData("game_update_entities")]
    [InlineData("internal_links")]
    [InlineData("link_graph_reports")]
    [InlineData("crawler_hits_daily")]
    [InlineData("indexation_checks")]
    [InlineData("users")]
    [InlineData("notification_channels")]
    [InlineData("watchlists")]
    [InlineData("watchlist_items")]
    [InlineData("alerts")]
    [InlineData("alert_notification_channels")]
    [InlineData("alert_events")]
    [InlineData("notification_outbox")]
    [InlineData("portfolios")]
    [InlineData("portfolio_holdings")]
    [InlineData("portfolio_valuation_daily")]
    [InlineData("inventory_imports")]
    [InlineData("newsletter_subscriptions")]
    [InlineData("entitlements")]
    [InlineData("export_usage_counters")]
    [InlineData("api_keys")]
    [InlineData("affiliate_clicks")]
    [InlineData("job_runs")]
    [InlineData("connector_health")]
    [InlineData("distribution_posts")]
    public async Task Every_table_the_sample_data_set_lists_has_rows(string table)
    {
        Assert.True(await CountAsync($"SELECT COUNT(*) FROM {table}") > 0, $"{table} has no rows.");
    }
}
