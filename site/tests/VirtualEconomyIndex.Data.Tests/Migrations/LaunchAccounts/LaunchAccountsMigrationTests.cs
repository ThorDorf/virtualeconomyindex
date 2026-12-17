using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchAccounts;

/// <summary>
/// The migration <c>LaunchAccounts</c> applied to an empty MySQL 8.4 container (DAT-013 step 6, data model section 6).
/// Tests that write rows with SQL do so in a transaction that is rolled back; the Identity test commits through
/// Entity Framework Core and deletes its user at the end, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LaunchAccountsMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;
    private const int MySqlCheckConstraintViolatedError = 3819;

    private static readonly string[] IdentityTableNames =
    [
        "users",
        "user_external_logins",
        "user_tokens",
        "user_claims",
        "roles",
        "user_roles",
        "role_claims",
    ];

    private static readonly string[] AccountTableNames =
    [
        "magic_link_tokens",
        "notification_channels",
        "watchlists",
        "watchlist_items",
        "alerts",
        "alert_notification_channels",
        "notification_throttle_counters",
        "alert_events",
        "notification_outbox",
        "portfolios",
        "inventory_imports",
        "newsletter_subscriptions",
        "portfolio_holdings",
        "portfolio_valuation_daily",
        "subscriptions",
        "entitlements",
        "export_usage_counters",
        "billing_webhook_events",
        "api_keys",
        "api_usage_counters",
        "affiliate_clicks",
        "account_deletions",
    ];

    private readonly MySqlContainerFixture fixture;

    public LaunchAccountsMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task AllTwentyNineTablesExist()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE()",
            connection);
        var existing = new HashSet<string>(StringComparer.Ordinal);
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                existing.Add(reader.GetString(0));
            }
        }

        Assert.Equal(7, IdentityTableNames.Length);
        Assert.Equal(22, AccountTableNames.Length);
        Assert.All(IdentityTableNames.Concat(AccountTableNames), tableName => Assert.Contains(tableName, existing));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedLaunchAccountsIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_LaunchAccounts", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task NoTableHasAColumnNamedIdUserIdOrRoleId()
    {
        Assert.Equal(0, await CountAsync(
            """
            SELECT COUNT(*) FROM information_schema.columns
            WHERE table_schema = DATABASE() AND column_name IN ('id', 'user_id', 'role_id')
            """));
    }

    [Fact]
    public async Task AlertsHasNoColumnNotificationChannelIdentifier()
    {
        Assert.Equal(0, await CountAsync(
            """
            SELECT COUNT(*) FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'alerts' AND column_name = 'notification_channel_identifier'
            """));
    }

    [Fact]
    public async Task AUserManagerCreatesAUserAddsASteamLoginAndFindsTheUserByThatLogin()
    {
        const string steamIdentifier = "76561197960287930";
        var email = "identity-probe@example.test";

        await using (var context = fixture.CreateContext())
        {
            using var userManager = CreateUserManager(context);
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = "Identity probe",
                PreferredCurrencyCode = "USD",
                QuietHoursStartLocal = new TimeOnly(22, 0),
                QuietHoursEndLocal = new TimeOnly(7, 30),
                LockoutEnd = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.FromHours(2)),
                CreatedAtUtc = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            };

            Assert.True((await userManager.CreateAsync(user)).Succeeded);
            Assert.True(user.Id > 0);
            Assert.True((await userManager.AddLoginAsync(user, new UserLoginInfo("Steam", steamIdentifier, "Steam"))).Succeeded);
        }

        try
        {
            await using var readContext = fixture.CreateContext();
            using var readManager = CreateUserManager(readContext);

            var found = await readManager.FindByLoginAsync("Steam", steamIdentifier);

            Assert.NotNull(found);
            Assert.Equal(email, found.Email);
            Assert.Equal(new TimeOnly(22, 0), found.QuietHoursStartLocal);
            Assert.Equal(new TimeOnly(7, 30), found.QuietHoursEndLocal);
            Assert.Equal(new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.Zero), found.LockoutEnd);
            Assert.Equal(found.Id, (await readManager.FindByEmailAsync(email))?.Id);
            Assert.Equal(
                1,
                await CountAsync(
                    "SELECT COUNT(*) FROM user_external_logins WHERE login_provider = 'Steam' AND provider_key = @key AND user_identifier = @user",
                    new MySqlParameter("@key", steamIdentifier),
                    new MySqlParameter("@user", found.Id)));
        }
        finally
        {
            await using var connection = await OpenConnectionAsync();
            await using var command = new MySqlCommand("DELETE FROM users WHERE normalized_email = @email", connection);
            command.Parameters.AddWithValue("@email", email.ToUpperInvariant());
            await command.ExecuteNonQueryAsync();
        }
    }

    [Fact]
    public async Task DeletingAUserRemovesItsOwnRowsAndKeepsSubscriptionsAndNewsletterConsent()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var indexIdentifier = await InsertIndexAsync(connection, transaction);
        var userIdentifier = await InsertUserAsync(connection, transaction, "deleted@example.test");

        var watchlistIdentifier = await InsertAsync(
            connection,
            transaction,
            "INSERT INTO watchlists (created_at_utc, user_identifier, name, is_default) VALUES (UTC_TIMESTAMP(), @user, 'Default', 1)",
            ("@user", userIdentifier));
        await InsertAsync(
            connection,
            transaction,
            "INSERT INTO watchlist_items (created_at_utc, watchlist_identifier, index_identifier, added_at_utc) VALUES (UTC_TIMESTAMP(), @watchlist, @index, UTC_TIMESTAMP())",
            ("@watchlist", watchlistIdentifier),
            ("@index", indexIdentifier));
        var channelIdentifier = await InsertNotificationChannelAsync(connection, transaction, userIdentifier);
        var alertIdentifier = await InsertIndexAlertAsync(connection, transaction, userIdentifier, indexIdentifier);
        await InsertAsync(
            connection,
            transaction,
            "INSERT INTO alert_notification_channels (alert_identifier, notification_channel_identifier) VALUES (@alert, @channel)",
            ("@alert", alertIdentifier),
            ("@channel", channelIdentifier));
        await InsertAlertEventAsync(connection, transaction, alertIdentifier, "2027-01-01 12:00:00");
        var portfolioIdentifier = await InsertAsync(
            connection,
            transaction,
            "INSERT INTO portfolios (created_at_utc, user_identifier, name, display_currency_code, game_identifier) VALUES (UTC_TIMESTAMP(), @user, 'Main', 'USD', 1)",
            ("@user", userIdentifier));
        var portfolioImportIdentifier = await InsertInventoryImportAsync(connection, transaction, userIdentifier, portfolioIdentifier, "PortfolioImportToken01");
        await InsertAsync(
            connection,
            transaction,
            "UPDATE portfolios SET last_inventory_import_identifier = @import WHERE identifier = @portfolio",
            ("@import", portfolioImportIdentifier),
            ("@portfolio", portfolioIdentifier));
        await InsertInventoryImportAsync(connection, transaction, userIdentifier, null, "OwnImportToken00000001");
        await InsertAsync(
            connection,
            transaction,
            "INSERT INTO portfolio_valuation_daily (portfolio_identifier, valuation_date, total_value, holding_count, priced_holding_count) VALUES (@portfolio, '2027-01-01', 12.5, 1, 1)",
            ("@portfolio", portfolioIdentifier));
        var subscriptionIdentifier = await InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO subscriptions (created_at_utc, user_identifier, provider_name, provider_customer_identifier, provider_subscription_identifier,
                plan_name, billing_period, status, currency_code, current_period_ends_at_utc, cancels_at_period_end, updated_at_utc)
            VALUES (UTC_TIMESTAMP(), @user, 'Probe', 'customer-1', 'subscription-1', 'Plus', 'Monthly', 'Active', 'EUR', UTC_TIMESTAMP(), 0, UTC_TIMESTAMP())
            """,
            ("@user", userIdentifier));
        await InsertAsync(
            connection,
            transaction,
            "INSERT INTO entitlements (user_identifier, plan_name, source_name, subscription_identifier, updated_at_utc) VALUES (@user, 'Plus', 'Subscription', @subscription, UTC_TIMESTAMP())",
            ("@user", userIdentifier),
            ("@subscription", subscriptionIdentifier));
        var newsletterIdentifier = await InsertNewsletterSubscriptionAsync(connection, transaction, userIdentifier, channelIdentifier, "DELETED@EXAMPLE.TEST", "DailyDigest");
        var apiKeyIdentifier = await InsertAsync(
            connection,
            transaction,
            "INSERT INTO api_keys (created_at_utc, user_identifier, name, key_prefix, key_hash, tier_name) VALUES (UTC_TIMESTAMP(), @user, 'Probe', 'vei_probe000', REPEAT('a', 64), 'Plus')",
            ("@user", userIdentifier));
        await InsertAsync(
            connection,
            transaction,
            "INSERT INTO api_usage_counters (api_key_identifier, usage_date, request_count, rejected_count) VALUES (@key, '2027-01-01', 10, 0)",
            ("@key", apiKeyIdentifier));

        await InsertAsync(connection, transaction, "DELETE FROM users WHERE identifier = @user", ("@user", userIdentifier));

        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM watchlists WHERE identifier = @value", watchlistIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM watchlist_items WHERE watchlist_identifier = @value", watchlistIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM alerts WHERE identifier = @value", alertIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM alert_notification_channels WHERE alert_identifier = @value", alertIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM alert_events WHERE alert_identifier = @value", alertIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM notification_channels WHERE identifier = @value", channelIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM portfolios WHERE identifier = @value", portfolioIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM portfolio_valuation_daily WHERE portfolio_identifier = @value", portfolioIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM inventory_imports WHERE user_identifier = @value OR portfolio_identifier IS NOT NULL", userIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM entitlements WHERE user_identifier = @value", userIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM api_keys WHERE identifier = @value", apiKeyIdentifier));
        Assert.Equal(0, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM api_usage_counters WHERE api_key_identifier = @value", apiKeyIdentifier));
        Assert.Equal(1, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM subscriptions WHERE identifier = @value AND user_identifier IS NULL", subscriptionIdentifier));
        Assert.Equal(
            1,
            await CountInAsync(
                connection,
                transaction,
                "SELECT COUNT(*) FROM newsletter_subscriptions WHERE identifier = @value AND user_identifier IS NULL AND notification_channel_identifier IS NULL",
                newsletterIdentifier));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task AnAlertWithBothOrNeitherTargetIsRejected(bool hasVariant, bool hasIndex)
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var userIdentifier = await InsertUserAsync(connection, transaction, "alert-target@example.test");
        var indexIdentifier = await InsertIndexAsync(connection, transaction);
        var variantIdentifier = await InsertVariantAsync(connection, transaction);

        var exception = await Assert.ThrowsAsync<MySqlException>(() => InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO alerts (created_at_utc, user_identifier, variant_identifier, index_identifier, condition_type, is_enabled, state)
            VALUES (UTC_TIMESTAMP(), @user, @variant, @index, 'PriceAbove', 1, 'Active')
            """,
            ("@user", userIdentifier),
            ("@variant", hasVariant ? variantIdentifier : null),
            ("@index", hasIndex ? indexIdentifier : null)));

        Assert.Equal(MySqlCheckConstraintViolatedError, exception.Number);
        Assert.Contains("ck_alerts_exactly_one_target", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task AnAlertWithOneTargetGetsTheDocumentedDefaultsAndAcceptsTwoChannels()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var userIdentifier = await InsertUserAsync(connection, transaction, "alert-channels@example.test");
        var indexIdentifier = await InsertIndexAsync(connection, transaction);
        var alertIdentifier = await InsertIndexAlertAsync(connection, transaction, userIdentifier, indexIdentifier);
        var firstChannel = await InsertNotificationChannelAsync(connection, transaction, userIdentifier);
        var secondChannel = await InsertNotificationChannelAsync(connection, transaction, userIdentifier);

        foreach (var channel in new[] { firstChannel, secondChannel })
        {
            await InsertAsync(
                connection,
                transaction,
                "INSERT INTO alert_notification_channels (alert_identifier, notification_channel_identifier) VALUES (@alert, @channel)",
                ("@alert", alertIdentifier),
                ("@channel", channel));
        }

        Assert.Equal(2, await CountInAsync(connection, transaction, "SELECT COUNT(*) FROM alert_notification_channels WHERE alert_identifier = @value", alertIdentifier));
        await using var command = new MySqlCommand(
            "SELECT price_basis, is_repeating, cooldown_minutes, is_armed, trigger_count FROM alerts WHERE identifier = @alert",
            connection,
            transaction);
        command.Parameters.AddWithValue("@alert", alertIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("ReferencePrice", reader.GetString(0));
        Assert.Equal(0, reader.GetInt32(1));
        Assert.Equal(1440, reader.GetInt32(2));
        Assert.Equal(1, reader.GetInt32(3));
        Assert.Equal(0, reader.GetInt32(4));
        await reader.DisposeAsync();
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    public async Task AWatchlistEntryWithTwoTargetsOrNoneIsRejected(bool hasItem, bool hasVariant, bool hasIndex)
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var userIdentifier = await InsertUserAsync(connection, transaction, "watchlist-target@example.test");
        var watchlistIdentifier = await InsertWatchlistAsync(connection, transaction, userIdentifier);
        var indexIdentifier = await InsertIndexAsync(connection, transaction);
        var variantIdentifier = await InsertVariantAsync(connection, transaction);
        var itemIdentifier = await ScalarInAsync(connection, transaction, "SELECT item_identifier FROM item_variants WHERE identifier = @value", variantIdentifier);

        var exception = await Assert.ThrowsAsync<MySqlException>(() => InsertWatchlistItemAsync(
            connection,
            transaction,
            watchlistIdentifier,
            hasItem ? itemIdentifier : null,
            hasVariant ? variantIdentifier : null,
            hasIndex ? indexIdentifier : null));

        Assert.Equal(MySqlCheckConstraintViolatedError, exception.Number);
        Assert.Contains("ck_watchlist_items_exactly_one_target", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task TheSameItemTwiceInOneWatchlistIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var userIdentifier = await InsertUserAsync(connection, transaction, "watchlist-duplicate@example.test");
        var watchlistIdentifier = await InsertWatchlistAsync(connection, transaction, userIdentifier);
        var variantIdentifier = await InsertVariantAsync(connection, transaction);
        var itemIdentifier = await ScalarInAsync(connection, transaction, "SELECT item_identifier FROM item_variants WHERE identifier = @value", variantIdentifier);
        await InsertWatchlistItemAsync(connection, transaction, watchlistIdentifier, itemIdentifier, null, null);

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertWatchlistItemAsync(connection, transaction, watchlistIdentifier, itemIdentifier, null, null));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_watchlist_items_watchlist_identifier_item_identifier", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task AlertEventsRejectsADuplicateAlertAndTriggerBucket()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var userIdentifier = await InsertUserAsync(connection, transaction, "alert-event@example.test");
        var indexIdentifier = await InsertIndexAsync(connection, transaction);
        var alertIdentifier = await InsertIndexAlertAsync(connection, transaction, userIdentifier, indexIdentifier);
        await InsertAlertEventAsync(connection, transaction, alertIdentifier, "2027-01-05 12:00:00");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertAlertEventAsync(connection, transaction, alertIdentifier, "2027-01-05 12:00:00"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_alert_events_alert_identifier_trigger_bucket_utc", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task NotificationOutboxRejectsADuplicateDeduplicationKey()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertOutboxMessageAsync(connection, transaction, "alert:812:2027-01-05T12:00:1");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertOutboxMessageAsync(connection, transaction, "alert:812:2027-01-05T12:00:1"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_notification_outbox_deduplication_key", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task NewsletterSubscriptionsRejectsADuplicateNormalizedEmailAndListName()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertNewsletterSubscriptionAsync(connection, transaction, null, null, "READER@EXAMPLE.TEST", "Weekly");
        await InsertNewsletterSubscriptionAsync(connection, transaction, null, null, "READER@EXAMPLE.TEST", "DailyDigest");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertNewsletterSubscriptionAsync(connection, transaction, null, null, "READER@EXAMPLE.TEST", "Weekly"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_newsletter_subscriptions_normalized_email_list_name", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData("users", "PRIMARY", "identifier")]
    [InlineData("users", "uq_users_normalized_user_name", "normalized_user_name")]
    [InlineData("users", "ix_users_normalized_email", "normalized_email")]
    [InlineData("user_external_logins", "PRIMARY", "login_provider,provider_key")]
    [InlineData("user_external_logins", "ix_user_external_logins_user_identifier", "user_identifier")]
    [InlineData("user_tokens", "PRIMARY", "user_identifier,login_provider,name")]
    [InlineData("user_claims", "ix_user_claims_user_identifier", "user_identifier")]
    [InlineData("roles", "uq_roles_normalized_name", "normalized_name")]
    [InlineData("user_roles", "PRIMARY", "user_identifier,role_identifier")]
    [InlineData("user_roles", "ix_user_roles_role_identifier", "role_identifier")]
    [InlineData("role_claims", "ix_role_claims_role_identifier", "role_identifier")]
    [InlineData("magic_link_tokens", "uq_magic_link_tokens_token_hash", "token_hash")]
    [InlineData("magic_link_tokens", "ix_magic_link_tokens_expires_at_utc", "expires_at_utc")]
    [InlineData("notification_channels", "ix_notification_channels_user_identifier", "user_identifier")]
    [InlineData("watchlist_items", "uq_watchlist_items_watchlist_identifier_item_identifier", "watchlist_identifier,item_identifier")]
    [InlineData("watchlist_items", "uq_watchlist_items_watchlist_identifier_variant_identifier", "watchlist_identifier,variant_identifier")]
    [InlineData("watchlist_items", "uq_watchlist_items_watchlist_identifier_index_identifier", "watchlist_identifier,index_identifier")]
    [InlineData("alerts", "ix_alerts_user_identifier", "user_identifier")]
    [InlineData("alerts", "ix_alerts_is_enabled_variant_identifier", "is_enabled,variant_identifier")]
    [InlineData("alert_notification_channels", "PRIMARY", "alert_identifier,notification_channel_identifier")]
    [InlineData("alert_notification_channels", "ix_alert_notification_channels_notification_channel_identifier", "notification_channel_identifier")]
    [InlineData("notification_throttle_counters", "PRIMARY", "user_identifier,channel_type,usage_date")]
    [InlineData("alert_events", "uq_alert_events_alert_identifier_trigger_bucket_utc", "alert_identifier,trigger_bucket_utc")]
    [InlineData("notification_outbox", "uq_notification_outbox_deduplication_key", "deduplication_key")]
    [InlineData("notification_outbox", "ix_notification_outbox_status_next_attempt_at_utc", "status,next_attempt_at_utc")]
    [InlineData("portfolios", "ix_portfolios_user_identifier", "user_identifier")]
    [InlineData("portfolios", "ix_portfolios_steam_identifier", "steam_identifier")]
    [InlineData("portfolios", "uq_portfolios_share_token", "share_token")]
    [InlineData("inventory_imports", "uq_inventory_imports_result_token", "result_token")]
    [InlineData("inventory_imports", "ix_inventory_imports_steam_game_requested", "steam_identifier,game_identifier,requested_at_utc")]
    [InlineData("inventory_imports", "ix_inventory_imports_status_requested_at_utc", "status,requested_at_utc")]
    [InlineData("inventory_imports", "ix_inventory_imports_expires_at_utc", "expires_at_utc")]
    [InlineData("newsletter_subscriptions", "uq_newsletter_subscriptions_normalized_email_list_name", "normalized_email,list_name")]
    [InlineData("newsletter_subscriptions", "uq_newsletter_subscriptions_confirmation_token_hash", "confirmation_token_hash")]
    [InlineData("newsletter_subscriptions", "uq_newsletter_subscriptions_unsubscribe_token_hash", "unsubscribe_token_hash")]
    [InlineData("newsletter_subscriptions", "ix_newsletter_subscriptions_user_identifier", "user_identifier")]
    [InlineData("newsletter_subscriptions", "ix_newsletter_subscriptions_list_name_status", "list_name,status")]
    [InlineData("portfolio_holdings", "ix_portfolio_holdings_portfolio_identifier", "portfolio_identifier")]
    [InlineData("portfolio_holdings", "ix_portfolio_holdings_variant_identifier", "variant_identifier")]
    [InlineData("portfolio_valuation_daily", "PRIMARY", "portfolio_identifier,valuation_date")]
    [InlineData("subscriptions", "uq_subscriptions_provider_name_provider_subscription_identifier", "provider_name,provider_subscription_identifier")]
    [InlineData("subscriptions", "ix_subscriptions_user_identifier", "user_identifier")]
    [InlineData("entitlements", "PRIMARY", "user_identifier")]
    [InlineData("export_usage_counters", "PRIMARY", "user_identifier,usage_date")]
    [InlineData("billing_webhook_events", "uq_billing_webhook_events_provider_event", "provider_name,provider_event_identifier")]
    [InlineData("api_keys", "uq_api_keys_key_hash", "key_hash")]
    [InlineData("api_keys", "ix_api_keys_user_identifier", "user_identifier")]
    [InlineData("api_usage_counters", "PRIMARY", "api_key_identifier,usage_date")]
    [InlineData("affiliate_clicks", "ix_affiliate_clicks_marketplace_identifier_clicked_at_utc", "marketplace_identifier,clicked_at_utc")]
    [InlineData("affiliate_clicks", "ix_affiliate_clicks_clicked_at_utc_country_code_device_class", "clicked_at_utc,country_code,device_class")]
    [InlineData("account_deletions", "ix_account_deletions_user_identifier", "user_identifier")]
    [InlineData("account_deletions", "ix_account_deletions_deleted_at_utc", "deleted_at_utc")]
    public async Task IndexHasTheDocumentedColumns(string tableName, string indexName, string columns)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT GROUP_CONCAT(column_name ORDER BY seq_in_index SEPARATOR ',')
            FROM information_schema.statistics
            WHERE table_schema = DATABASE() AND table_name = @tableName AND index_name = @indexName
            """,
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@indexName", indexName);
        var result = await command.ExecuteScalarAsync();

        Assert.False(result is null or DBNull, $"{tableName}.{indexName} does not exist");
        Assert.Equal(columns, (string)result!);
    }

    [Theory]
    [InlineData("user_external_logins", "fk_user_external_logins_user_identifier", "users", "CASCADE")]
    [InlineData("user_tokens", "fk_user_tokens_user_identifier", "users", "CASCADE")]
    [InlineData("user_claims", "fk_user_claims_user_identifier", "users", "CASCADE")]
    [InlineData("user_roles", "fk_user_roles_user_identifier", "users", "CASCADE")]
    [InlineData("user_roles", "fk_user_roles_role_identifier", "roles", "CASCADE")]
    [InlineData("role_claims", "fk_role_claims_role_identifier", "roles", "CASCADE")]
    [InlineData("magic_link_tokens", "fk_magic_link_tokens_user_identifier", "users", "CASCADE")]
    [InlineData("notification_channels", "fk_notification_channels_user_identifier", "users", "CASCADE")]
    [InlineData("watchlists", "fk_watchlists_user_identifier", "users", "CASCADE")]
    [InlineData("watchlist_items", "fk_watchlist_items_watchlist_identifier", "watchlists", "CASCADE")]
    [InlineData("watchlist_items", "fk_watchlist_items_item_identifier", "items", "RESTRICT")]
    [InlineData("watchlist_items", "fk_watchlist_items_variant_identifier", "item_variants", "RESTRICT")]
    [InlineData("watchlist_items", "fk_watchlist_items_index_identifier", "indexes", "RESTRICT")]
    [InlineData("alerts", "fk_alerts_user_identifier", "users", "CASCADE")]
    [InlineData("alerts", "fk_alerts_variant_identifier", "item_variants", "RESTRICT")]
    [InlineData("alerts", "fk_alerts_index_identifier", "indexes", "RESTRICT")]
    [InlineData("alerts", "fk_alerts_marketplace_identifier", "marketplaces", "RESTRICT")]
    [InlineData("alert_notification_channels", "fk_alert_notification_channels_alert_identifier", "alerts", "CASCADE")]
    [InlineData("alert_notification_channels", "fk_alert_notification_channels_notification_channel_identifier", "notification_channels", "CASCADE")]
    [InlineData("notification_throttle_counters", "fk_notification_throttle_counters_user_identifier", "users", "CASCADE")]
    [InlineData("alert_events", "fk_alert_events_alert_identifier", "alerts", "CASCADE")]
    [InlineData("alert_events", "fk_alert_events_notification_outbox_identifier", "notification_outbox", "SET NULL")]
    [InlineData("notification_outbox", "fk_notification_outbox_user_identifier", "users", "SET NULL")]
    [InlineData("portfolios", "fk_portfolios_user_identifier", "users", "CASCADE")]
    [InlineData("portfolios", "fk_portfolios_game_identifier", "games", "RESTRICT")]
    [InlineData("portfolios", "fk_portfolios_last_inventory_import_identifier", "inventory_imports", "SET NULL")]
    [InlineData("inventory_imports", "fk_inventory_imports_game_identifier", "games", "RESTRICT")]
    [InlineData("inventory_imports", "fk_inventory_imports_user_identifier", "users", "CASCADE")]
    [InlineData("inventory_imports", "fk_inventory_imports_portfolio_identifier", "portfolios", "CASCADE")]
    [InlineData("newsletter_subscriptions", "fk_newsletter_subscriptions_user_identifier", "users", "SET NULL")]
    [InlineData("newsletter_subscriptions", "fk_newsletter_subscriptions_notification_channel_identifier", "notification_channels", "SET NULL")]
    [InlineData("portfolio_holdings", "fk_portfolio_holdings_portfolio_identifier", "portfolios", "CASCADE")]
    [InlineData("portfolio_holdings", "fk_portfolio_holdings_variant_identifier", "item_variants", "RESTRICT")]
    [InlineData("portfolio_valuation_daily", "fk_portfolio_valuation_daily_portfolio_identifier", "portfolios", "CASCADE")]
    [InlineData("subscriptions", "fk_subscriptions_user_identifier", "users", "SET NULL")]
    [InlineData("entitlements", "fk_entitlements_user_identifier", "users", "CASCADE")]
    [InlineData("entitlements", "fk_entitlements_subscription_identifier", "subscriptions", "SET NULL")]
    [InlineData("export_usage_counters", "fk_export_usage_counters_user_identifier", "users", "CASCADE")]
    [InlineData("api_keys", "fk_api_keys_user_identifier", "users", "CASCADE")]
    [InlineData("api_usage_counters", "fk_api_usage_counters_api_key_identifier", "api_keys", "CASCADE")]
    [InlineData("affiliate_clicks", "fk_affiliate_clicks_marketplace_identifier", "marketplaces", "RESTRICT")]
    [InlineData("affiliate_clicks", "fk_affiliate_clicks_variant_identifier", "item_variants", "RESTRICT")]
    public async Task ForeignKeyHasTheDocumentedDeleteRule(string tableName, string constraintName, string referencedTableName, string deleteRule)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT referenced_table_name, delete_rule FROM information_schema.referential_constraints
            WHERE constraint_schema = DATABASE() AND table_name = @tableName AND constraint_name = @constraintName
            """,
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@constraintName", constraintName);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync(), $"{constraintName} does not exist");
        Assert.Equal(referencedTableName, reader.GetString(0));
        Assert.Equal(deleteRule, reader.GetString(1));
    }

    [Theory]
    [InlineData("account_deletions")]
    [InlineData("billing_webhook_events")]
    public async Task LogTablesHaveNoForeignKey(string tableName)
    {
        Assert.Equal(
            0,
            await CountAsync(
                "SELECT COUNT(*) FROM information_schema.referential_constraints WHERE constraint_schema = DATABASE() AND table_name = @tableName",
                new MySqlParameter("@tableName", tableName)));
    }

    [Theory]
    [InlineData("magic_link_tokens", "token_hash")]
    [InlineData("notification_channels", "verification_token_hash")]
    [InlineData("notification_outbox", "deduplication_key")]
    [InlineData("portfolios", "share_token")]
    [InlineData("inventory_imports", "result_token")]
    [InlineData("inventory_imports", "requester_address_hash")]
    [InlineData("newsletter_subscriptions", "confirmation_token_hash")]
    [InlineData("newsletter_subscriptions", "unsubscribe_token_hash")]
    [InlineData("api_keys", "key_hash")]
    [InlineData("affiliate_clicks", "address_hash")]
    public async Task ExactMatchColumnsUseBinaryCollation(string tableName, string columnName)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT collation_name FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);

        Assert.Equal("utf8mb4_0900_bin", (string?)await command.ExecuteScalarAsync());
    }

    [Theory]
    [InlineData("users", "identifier", "bigint", "NO")]
    [InlineData("users", "normalized_email", "varchar(256)", "YES")]
    [InlineData("users", "security_stamp", "varchar(64)", "YES")]
    [InlineData("users", "concurrency_stamp", "varchar(64)", "YES")]
    [InlineData("users", "lockout_end_utc", "datetime", "YES")]
    [InlineData("users", "display_name", "varchar(60)", "NO")]
    [InlineData("users", "preferred_currency_code", "varchar(10)", "NO")]
    [InlineData("users", "time_zone_name", "varchar(64)", "YES")]
    [InlineData("users", "quiet_hours_start_local", "time", "YES")]
    [InlineData("users", "quiet_hours_end_local", "time", "YES")]
    [InlineData("users", "inactivity_warning_sent_at_utc", "datetime", "YES")]
    [InlineData("users", "created_at_utc", "datetime", "NO")]
    [InlineData("user_external_logins", "login_provider", "varchar(64)", "NO")]
    [InlineData("user_external_logins", "provider_key", "varchar(128)", "NO")]
    [InlineData("user_external_logins", "provider_display_name", "varchar(100)", "YES")]
    [InlineData("user_external_logins", "provider_avatar_url", "varchar(500)", "YES")]
    [InlineData("user_external_logins", "user_identifier", "bigint", "NO")]
    [InlineData("roles", "identifier", "bigint", "NO")]
    [InlineData("user_roles", "role_identifier", "bigint", "NO")]
    [InlineData("magic_link_tokens", "token_hash", "char(64)", "NO")]
    [InlineData("notification_channels", "address", "varchar(1000)", "NO")]
    [InlineData("notification_channels", "consecutive_failure_count", "tinyint", "NO")]
    [InlineData("watchlist_items", "index_identifier", "smallint", "YES")]
    [InlineData("watchlist_items", "value_when_added", "decimal(18,4)", "YES")]
    [InlineData("alerts", "price_basis", "varchar(16)", "NO")]
    [InlineData("alerts", "window_key", "varchar(8)", "YES")]
    [InlineData("alerts", "is_armed", "tinyint(1)", "NO")]
    [InlineData("notification_throttle_counters", "usage_date", "date", "NO")]
    [InlineData("notification_outbox", "payload", "json", "NO")]
    [InlineData("notification_outbox", "attempt_count", "tinyint", "NO")]
    [InlineData("portfolios", "share_token", "char(22)", "YES")]
    [InlineData("portfolios", "share_card_snapshot", "json", "YES")]
    [InlineData("portfolios", "steam_identifier", "varchar(20)", "YES")]
    [InlineData("inventory_imports", "result_token", "char(22)", "NO")]
    [InlineData("inventory_imports", "total_value", "decimal(20,4)", "YES")]
    [InlineData("inventory_imports", "result", "json", "YES")]
    [InlineData("newsletter_subscriptions", "re_engagement_email_count", "tinyint", "NO")]
    [InlineData("portfolio_holdings", "quantity", "decimal(18,4)", "NO")]
    [InlineData("portfolio_holdings", "purchased_on", "date", "YES")]
    [InlineData("portfolio_valuation_daily", "total_value", "decimal(20,4)", "NO")]
    [InlineData("portfolio_valuation_daily", "total_cost", "decimal(20,4)", "YES")]
    [InlineData("subscriptions", "user_identifier", "bigint", "YES")]
    [InlineData("subscriptions", "billing_period", "varchar(16)", "NO")]
    [InlineData("billing_webhook_events", "payload", "json", "NO")]
    [InlineData("api_keys", "key_prefix", "char(12)", "NO")]
    [InlineData("api_keys", "last_used_on", "date", "YES")]
    [InlineData("api_usage_counters", "request_count", "bigint", "NO")]
    [InlineData("affiliate_clicks", "country_code", "char(2)", "YES")]
    [InlineData("affiliate_clicks", "device_class", "varchar(16)", "NO")]
    [InlineData("account_deletions", "user_identifier", "bigint", "NO")]
    public async Task ColumnHasTheDocumentedType(string tableName, string columnName, string columnType, string isNullable)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT column_type, is_nullable FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync(), $"{tableName}.{columnName} does not exist");
        Assert.Equal(columnType, reader.GetString(0));
        Assert.Equal(isNullable, reader.GetString(1));
    }

    [Theory]
    [InlineData("alerts", "price_basis", "ReferencePrice")]
    [InlineData("alerts", "is_repeating", "0")]
    [InlineData("alerts", "cooldown_minutes", "1440")]
    [InlineData("alerts", "is_armed", "1")]
    [InlineData("alerts", "trigger_count", "0")]
    [InlineData("portfolios", "is_share_enabled", "0")]
    [InlineData("portfolios", "is_steam_name_shown", "0")]
    [InlineData("newsletter_subscriptions", "re_engagement_email_count", "0")]
    public async Task ColumnHasTheDocumentedDefault(string tableName, string columnName, string defaultValue)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT column_default FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);

        Assert.Equal(defaultValue, Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    private static UserManager<ApplicationUser> CreateUserManager(VirtualEconomyIndexDbContext context)
    {
        var store = new UserStore<ApplicationUser, ApplicationRole, VirtualEconomyIndexDbContext, long, IdentityUserClaim<long>, IdentityUserRole<long>, ApplicationUserLogin, IdentityUserToken<long>, IdentityRoleClaim<long>>(context);
        return new UserManager<ApplicationUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [new UserValidator<ApplicationUser>()],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    private static Task<long> InsertUserAsync(MySqlConnection connection, MySqlTransaction transaction, string email)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO users (user_name, normalized_user_name, email, normalized_email, email_confirmed, phone_number_confirmed,
                two_factor_enabled, lockout_enabled, access_failed_count, display_name, preferred_currency_code, created_at_utc)
            VALUES (@email, UPPER(@email), @email, UPPER(@email), 1, 0, 0, 1, 0, 'Probe', 'USD', UTC_TIMESTAMP())
            """,
            ("@email", email));
    }

    private static Task<long> InsertIndexAsync(MySqlConnection connection, MySqlTransaction transaction)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO indexes (created_at_utc, slug, name, configuration_key, base_value, base_date, divisor, status)
            VALUES (UTC_TIMESTAMP(), CONCAT('probe-index-', UUID_SHORT()), 'Probe index', 'Probe', 1000, '2027-01-01', 1, 'Live')
            """);
    }

    private static async Task<long> InsertVariantAsync(MySqlConnection connection, MySqlTransaction transaction)
    {
        var itemIdentifier = await InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO items (game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            VALUES (1, 1, CONCAT('probe-item-', UUID_SHORT()), 'Probe item', CONCAT('probe-item-', UUID_SHORT()), 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP())
            """);
        return await InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO item_variants (item_identifier, game_identifier, slug, label, sort_order, status, created_at_utc)
            VALUES (@item, 1, 'default', 'Default', 1, 'Active', UTC_TIMESTAMP())
            """,
            ("@item", itemIdentifier));
    }

    private static Task<long> InsertWatchlistAsync(MySqlConnection connection, MySqlTransaction transaction, long userIdentifier)
    {
        return InsertAsync(
            connection,
            transaction,
            "INSERT INTO watchlists (created_at_utc, user_identifier, name, is_default) VALUES (UTC_TIMESTAMP(), @user, 'Default', 1)",
            ("@user", userIdentifier));
    }

    private static Task<long> InsertWatchlistItemAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long watchlistIdentifier,
        long? itemIdentifier,
        long? variantIdentifier,
        long? indexIdentifier)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO watchlist_items (created_at_utc, watchlist_identifier, item_identifier, variant_identifier, index_identifier, added_at_utc)
            VALUES (UTC_TIMESTAMP(), @watchlist, @item, @variant, @index, UTC_TIMESTAMP())
            """,
            ("@watchlist", watchlistIdentifier),
            ("@item", itemIdentifier),
            ("@variant", variantIdentifier),
            ("@index", indexIdentifier));
    }

    private static Task<long> InsertNotificationChannelAsync(MySqlConnection connection, MySqlTransaction transaction, long userIdentifier)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO notification_channels (created_at_utc, user_identifier, channel_type, address, is_verified, is_enabled, consecutive_failure_count)
            VALUES (UTC_TIMESTAMP(), @user, 'Email', 'probe@example.test', 1, 1, 0)
            """,
            ("@user", userIdentifier));
    }

    private static Task<long> InsertIndexAlertAsync(MySqlConnection connection, MySqlTransaction transaction, long userIdentifier, long indexIdentifier)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO alerts (created_at_utc, user_identifier, index_identifier, condition_type, threshold_value, is_enabled, state)
            VALUES (UTC_TIMESTAMP(), @user, @index, 'PriceAbove', 1100, 1, 'Active')
            """,
            ("@user", userIdentifier),
            ("@index", indexIdentifier));
    }

    private static Task<long> InsertAlertEventAsync(MySqlConnection connection, MySqlTransaction transaction, long alertIdentifier, string triggerBucketUtc)
    {
        return InsertAsync(
            connection,
            transaction,
            "INSERT INTO alert_events (created_at_utc, alert_identifier, trigger_bucket_utc, observed_value) VALUES (UTC_TIMESTAMP(), @alert, @bucket, 1105)",
            ("@alert", alertIdentifier),
            ("@bucket", triggerBucketUtc));
    }

    private static Task<long> InsertOutboxMessageAsync(MySqlConnection connection, MySqlTransaction transaction, string deduplicationKey)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO notification_outbox (created_at_utc, channel_type, recipient_address, template_name, payload, deduplication_key, status, attempt_count, next_attempt_at_utc)
            VALUES (UTC_TIMESTAMP(), 'Email', 'probe@example.test', 'AlertTriggered', '{}', @key, 'Pending', 0, UTC_TIMESTAMP())
            """,
            ("@key", deduplicationKey));
    }

    private static Task<long> InsertInventoryImportAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long? userIdentifier,
        long? portfolioIdentifier,
        string resultToken)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO inventory_imports (created_at_utc, steam_identifier, game_identifier, user_identifier, portfolio_identifier, result_token, status, requested_at_utc)
            VALUES (UTC_TIMESTAMP(), '76561197960287930', 1, @user, @portfolio, @token, 'Queued', UTC_TIMESTAMP())
            """,
            ("@user", userIdentifier),
            ("@portfolio", portfolioIdentifier),
            ("@token", resultToken));
    }

    private static Task<long> InsertNewsletterSubscriptionAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        long? userIdentifier,
        long? notificationChannelIdentifier,
        string normalizedEmail,
        string listName)
    {
        return InsertAsync(
            connection,
            transaction,
            """
            INSERT INTO newsletter_subscriptions (created_at_utc, email, normalized_email, user_identifier, list_name, notification_channel_identifier,
                status, source_name, consent_text_version, unsubscribe_token_hash)
            VALUES (UTC_TIMESTAMP(), LOWER(@email), @email, @user, @list, @channel, 'Confirmed', 'Footer', 'v1', SHA2(UUID(), 256))
            """,
            ("@email", normalizedEmail),
            ("@user", userIdentifier),
            ("@list", listName),
            ("@channel", notificationChannelIdentifier));
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant; values travel as parameters.")]
    private static async Task<long> InsertAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string sql,
        params (string Name, object? Value)[] parameters)
    {
        await using var command = new MySqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
        return command.LastInsertedId;
    }

    private static async Task<long> CountInAsync(MySqlConnection connection, MySqlTransaction transaction, string sql, long value)
    {
        return await ScalarInAsync(connection, transaction, sql, value);
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant; values travel as parameters.")]
    private static async Task<long> ScalarInAsync(MySqlConnection connection, MySqlTransaction transaction, string sql, long value)
    {
        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@value", value);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant; values travel as parameters.")]
    private async Task<long> CountAsync(string sql, params MySqlParameter[] parameters)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }
}
