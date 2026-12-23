using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataRetentionJob;

/// <summary>ING-026 step 4: one integration test per rule; an old row goes, a young row stays.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RetentionRuleIntegrationTests : IClassFixture<RetentionRuleIntegrationTests.ResetOnDispose>
{
    private static readonly DataRetentionJobOptions Defaults = new();
    private static int uniqueNumber;

    private readonly DatabaseFixture fixture;

    public RetentionRuleIntegrationTests(DatabaseFixture fixture, ResetOnDispose resetOnDispose)
    {
        this.fixture = fixture;
        resetOnDispose.Fixture = fixture;
    }

    private static readonly string[] TableNameList =
    [
        "price_observations",
        "price_rollups_hourly",
        "reference_price_hourly",
        "job_runs",
        "cache_invalidation_events",
        "index_values",
        "market_capitalisation_snapshots",
        "alert_events",
        "affiliate_clicks",
        "notification_outbox",
        "magic_link_tokens",
        "billing_webhook_events",
        "account_deletions",
        "notification_throttle_counters",
        "export_usage_counters",
        "inventory_imports",
        "newsletter_subscriptions",
        "application_log",
    ];

    public static TheoryData<string> TableNames
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var name in TableNameList)
            {
                data.Add(name);
            }

            return data;
        }
    }

    [Fact]
    public void EveryRuleOfTheJobHasATest()
    {
        using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        using var scope = provider.CreateScope();

        var registered = scope.ServiceProvider.GetServices<IRetentionRule>().Select(rule => rule.TableName).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(TableNameList.Order(StringComparer.Ordinal), registered);
    }

    [Theory]
    [MemberData(nameof(TableNames))]
    public async Task AnOldRowGoesAndAYoungRowStays(string tableName)
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var (deleted, kept) = Rows(tableName, now);
        await using (var connection = await OpenConnectionAsync())
        {
            foreach (var statement in deleted.Concat(kept))
            {
                await ExecuteAsync(connection, statement);
            }
        }

        var countBefore = await CountAsync(tableName);
        await using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == tableName);

        var first = await rule.DeleteBatchAsync(now, 100, CancellationToken.None);
        var second = await rule.DeleteBatchAsync(now, 100, CancellationToken.None);

        Assert.Equal(deleted.Count, first);
        Assert.Equal(0, second);
        Assert.Equal(countBefore - deleted.Count, await CountAsync(tableName));
    }

    [Fact]
    public async Task ABatchOfTwoDeletesFiveRowsInThreeCallsAndDailyRowsStay()
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var old = Text(now.AddDays(-Defaults.HourlyRollupDays - 3));
        await using (var connection = await OpenConnectionAsync())
        {
            for (var hour = 0; hour < 5; hour++)
            {
                await ExecuteAsync(connection, IndexValue("Hourly", now.AddDays(-Defaults.HourlyRollupDays - 3).AddHours(hour)));
            }

            await ExecuteAsync(connection, IndexValue("Daily", now.AddDays(-Defaults.HourlyRollupDays - 3)));
            await ExecuteAsync(connection, $"INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) VALUES ('Game', 9001, '{old}', 1, 1, 1, 1)");
        }

        var indexValuesBefore = await CountAsync("index_values");
        var capitalisationBefore = await CountAsync("market_capitalisation_snapshots");
        await using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == "index_values");

        var results = new[]
        {
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
            await rule.DeleteBatchAsync(now, 2, CancellationToken.None),
        };
        var capitalisationRule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == "market_capitalisation_snapshots");
        var capitalisationDeleted = await capitalisationRule.DeleteBatchAsync(now, 2, CancellationToken.None);

        Assert.Equal([2, 2, 1], results);
        Assert.Equal(indexValuesBefore - 5, await CountAsync("index_values"));
        Assert.Equal(0, capitalisationDeleted);
        Assert.Equal(capitalisationBefore, await CountAsync("market_capitalisation_snapshots"));
    }

    [Fact]
    public async Task EveryPeriodIsReadFromTheRetentionOptions()
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        await using (var connection = await OpenConnectionAsync())
        {
            await ExecuteAsync(connection, JobRun(now.AddDays(-2)));
        }

        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddDataRetentionJob(fixture.SampleConfiguration);
            services.Configure<DataRetentionJobOptions>(options => options.JobRunDays = 1);
        });
        await using var scope = provider.CreateAsyncScope();
        var rule = scope.ServiceProvider.GetServices<IRetentionRule>().Single(candidate => candidate.TableName == "job_runs");

        Assert.Equal(1, await rule.DeleteBatchAsync(now, 100, CancellationToken.None));
    }

    private static (List<string> Deleted, List<string> Kept) Rows(string tableName, DateTime now)
    {
        string Old(int days) => Text(now.AddDays(-days - 1));
        string Young(int days) => Text(now.AddDays(-days + 1));
        var options = Defaults;

        return tableName switch
        {
            "price_observations" => (
                [$"INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '{Old(options.RawObservationDays)}', 1.5, 3)"],
                [$"INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '{Young(options.RawObservationDays)}', 1.5, 3)"]),
            "price_rollups_hourly" => (
                [$"INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, observation_count) VALUES (1, 1, '{Old(options.HourlyRollupDays)}', 1)"],
                [$"INSERT INTO price_rollups_hourly (variant_identifier, marketplace_identifier, bucket_start_utc, observation_count) VALUES (1, 1, '{Young(options.HourlyRollupDays)}', 1)"]),
            "reference_price_hourly" => (
                [$"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES (1, '{Old(options.HourlyRollupDays)}', 1.5, 2, 3)"],
                [$"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES (1, '{Young(options.HourlyRollupDays)}', 1.5, 2, 3)"]),
            "job_runs" => (
                [JobRun(now.AddDays(-options.JobRunDays - 1))],
                [JobRun(now.AddDays(-options.JobRunDays + 1))]),
            "cache_invalidation_events" => (
                [$"INSERT INTO cache_invalidation_events (created_at_utc, tag, purges_edge) VALUES ('{Old(options.CacheInvalidationEventDays)}', 'item:1', 0)"],
                [$"INSERT INTO cache_invalidation_events (created_at_utc, tag, purges_edge) VALUES ('{Text(now)}', 'item:2', 0)"]),
            "index_values" => (
                [IndexValue("Hourly", now.AddDays(-options.HourlyRollupDays - 1))],
                [
                    IndexValue("Hourly", now.AddDays(-options.HourlyRollupDays + 1)),
                    IndexValue("Daily", now.AddDays(-options.HourlyRollupDays - 1)),
                    IndexValue("Daily", now.AddDays(-options.HourlyRollupDays - 400)),
                ]),
            "market_capitalisation_snapshots" => (
                [$"INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) VALUES ('Game', 9001, '{Old(options.HourlyRollupDays)}', 0, 1, 1, 1)"],
                [
                    $"INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) VALUES ('Game', 9001, '{Young(options.HourlyRollupDays)}', 0, 1, 1, 1)",
                    $"INSERT INTO market_capitalisation_snapshots (scope_type, scope_identifier, snapshot_at_utc, is_daily_close, listed_value, variant_count, priced_variant_count) VALUES ('Game', 9001, '{Old(options.HourlyRollupDays + 1)}', 1, 1, 1, 1)",
                ]),
            "alert_events" => (
                [$"INSERT INTO alert_events (created_at_utc, alert_identifier, trigger_bucket_utc, observed_value) VALUES ('{Old(options.AlertEventDays)}', 1, '{Old(options.AlertEventDays)}', 1)"],
                [$"INSERT INTO alert_events (created_at_utc, alert_identifier, trigger_bucket_utc, observed_value) VALUES ('{Young(options.AlertEventDays)}', 1, '{Young(options.AlertEventDays)}', 1)"]),
            "affiliate_clicks" => (
                [AffiliateClick(Old(options.AffiliateClickDays))],
                [AffiliateClick(Young(options.AffiliateClickDays))]),
            "notification_outbox" => (
                [
                    NotificationOutbox("Sent", Old(options.NotificationOutboxDays)),
                    NotificationOutbox("Failed", Old(options.NotificationOutboxDays)),
                    NotificationOutbox("Cancelled", Old(options.NotificationOutboxDays)),
                ],
                [
                    NotificationOutbox("Pending", Old(options.NotificationOutboxDays)),
                    NotificationOutbox("Sent", Young(options.NotificationOutboxDays)),
                ]),
            "magic_link_tokens" => ([MagicLinkToken(Old(1))], [MagicLinkToken(Young(1))]),
            "billing_webhook_events" => (
                [BillingWebhookEvent(Old(options.WebhookEventDays), processed: true)],
                [
                    BillingWebhookEvent(Old(options.WebhookEventDays), processed: false),
                    BillingWebhookEvent(Young(options.WebhookEventDays), processed: true),
                ]),
            "account_deletions" => (
                [$"INSERT INTO account_deletions (created_at_utc, user_identifier, deleted_at_utc, reason) VALUES ('{Old(options.AccountDeletionLogDays)}', 1001, '{Old(options.AccountDeletionLogDays)}', 'UserRequest')"],
                [$"INSERT INTO account_deletions (created_at_utc, user_identifier, deleted_at_utc, reason) VALUES ('{Young(options.AccountDeletionLogDays)}', 1002, '{Young(options.AccountDeletionLogDays)}', 'Inactivity')"]),
            "notification_throttle_counters" => (
                [$"INSERT INTO notification_throttle_counters (user_identifier, channel_type, usage_date, sent_count, suppressed_count) VALUES (1, 'Email', '{DateText(now.AddDays(-options.ThrottleCounterDays - 1))}', 1, 0)"],
                [$"INSERT INTO notification_throttle_counters (user_identifier, channel_type, usage_date, sent_count, suppressed_count) VALUES (1, 'Email', '{DateText(now.AddDays(-options.ThrottleCounterDays + 1))}', 1, 0)"]),
            "export_usage_counters" => (
                [$"INSERT INTO export_usage_counters (user_identifier, usage_date, csv_export_count, bulk_export_count) VALUES (1, '{DateText(now.AddDays(-options.ExportUsageCounterDays - 1))}', 1, 0)"],
                [$"INSERT INTO export_usage_counters (user_identifier, usage_date, csv_export_count, bulk_export_count) VALUES (1, '{DateText(now.AddDays(-options.ExportUsageCounterDays + 1))}', 1, 0)"]),
            "inventory_imports" => (
                [InventoryImport(Text(now.AddHours(-1)))],
                [
                    InventoryImport(Text(now.AddHours(1))),
                    InventoryImport(null),
                ]),
            "newsletter_subscriptions" => (
                [
                    Newsletter("PendingConfirmation", Text(now.AddHours(-100)), null),
                    Newsletter("Unsubscribed", Text(now.AddDays(-options.NewsletterConsentProofDays - 10)), Text(now.AddDays(-options.NewsletterConsentProofDays - 1))),
                ],
                [
                    Newsletter("PendingConfirmation", Text(now.AddHours(-1)), null),
                    Newsletter("Unsubscribed", Text(now.AddDays(-options.NewsletterConsentProofDays - 10)), Text(now.AddDays(-options.NewsletterConsentProofDays + 1))),
                    Newsletter("Confirmed", Text(now.AddDays(-options.NewsletterConsentProofDays - 10)), null),
                ]),
            "application_log" => (
                [$"INSERT INTO application_log (logged_at_utc, level, category, message) VALUES ('{Old(options.ApplicationLogDays)}', 'Warning', 'Test', 'old')"],
                [$"INSERT INTO application_log (logged_at_utc, level, category, message) VALUES ('{Young(options.ApplicationLogDays)}', 'Warning', 'Test', 'young')"]),
            _ => throw new ArgumentOutOfRangeException(nameof(tableName), tableName, "No rows are defined for this table."),
        };
    }

    private static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private static string DateText(DateTime value) => value.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static int Next() => Interlocked.Increment(ref uniqueNumber);

    private static string JobRun(DateTime startedAtUtc) =>
        $"INSERT INTO job_runs (created_at_utc, job_name, started_at_utc, status, processed_count, failed_count, host_name) VALUES ('{Text(startedAtUtc)}', 'TestJob', '{Text(startedAtUtc)}', 'Succeeded', 0, 0, 'test')";

    private static string IndexValue(string granularity, DateTime periodStartUtc) =>
        $"INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final) VALUES (9001, '{granularity}', '{Text(periodStartUtc)}', 100, 100, 10, 1)";

    private static string AffiliateClick(string clickedAt) =>
        $"INSERT INTO affiliate_clicks (created_at_utc, clicked_at_utc, marketplace_identifier, page_type, placement, is_affiliate_link, address_hash, device_class) VALUES ('{clickedAt}', '{clickedAt}', 1, 'Item', 'Table', 0, '{new string('a', 64)}', 'Desktop')";

    private static string NotificationOutbox(string status, string createdAt) =>
        $"INSERT INTO notification_outbox (created_at_utc, channel_type, recipient_address, template_name, payload, deduplication_key, status, attempt_count, next_attempt_at_utc) VALUES ('{createdAt}', 'Email', 'recipient', 'Test', '{{}}', 'key-{Next()}', '{status}', 0, '{createdAt}')";

    private static string MagicLinkToken(string expiresAt) =>
        $"INSERT INTO magic_link_tokens (created_at_utc, email, token_hash, expires_at_utc) VALUES ('{expiresAt}', 'a@example.test', '{Next().ToString("D64", System.Globalization.CultureInfo.InvariantCulture)}', '{expiresAt}')";

    private static string BillingWebhookEvent(string createdAt, bool processed) =>
        $"INSERT INTO billing_webhook_events (created_at_utc, provider_name, provider_event_identifier, event_type, payload, processed_at_utc) VALUES ('{createdAt}', 'Test', 'event-{Next()}', 'Test', '{{}}', {(processed ? $"'{createdAt}'" : "NULL")})";

    private static string InventoryImport(string? expiresAt) =>
        $"INSERT INTO inventory_imports (created_at_utc, steam_identifier, game_identifier, result_token, status, requested_at_utc, expires_at_utc) VALUES ('2027-01-01 00:00:00', '1', 1, '{Next().ToString("D22", System.Globalization.CultureInfo.InvariantCulture)}', 'Completed', '2027-01-01 00:00:00', {(expiresAt is null ? "NULL" : $"'{expiresAt}'")})";

    private static string Newsletter(string status, string createdAt, string? unsubscribedAt)
    {
        var number = Next();
        var unsubscribed = unsubscribedAt is null ? "NULL" : $"'{unsubscribedAt}'";
        return $"INSERT INTO newsletter_subscriptions (created_at_utc, email, normalized_email, list_name, status, source_name, consent_text_version, unsubscribe_token_hash, re_engagement_email_count, confirmation_sent_at_utc, unsubscribed_at_utc) VALUES ('{createdAt}', 'a{number}@example.test', 'a{number}@example.test', 'Weekly', '{status}', 'Footer', '2027-01', '{number.ToString("D64", System.Globalization.CultureInfo.InvariantCulture)}', 0, '{createdAt}', {unsubscribed})";
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection, "SET FOREIGN_KEY_CHECKS = 0");
        return connection;
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string statement)
    {
#pragma warning disable CA2100 // Test statements are constants built in this file.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync(string tableName)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The table name is one of the constants of this class.
        await using var command = new MySqlCommand($"SELECT COUNT(*) FROM {tableName}", connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public sealed class ResetOnDispose : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            if (Fixture is not null)
            {
                await Fixture.ResetAsync();
            }
        }
    }
}
