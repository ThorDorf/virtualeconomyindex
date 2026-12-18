using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Dat085AddGrowthAndDistribution;

/// <summary>
/// The migration <c>Dat085AddGrowthAndDistribution</c> applied to an empty MySQL 8.4 container (DAT-085 step 6, data model section 2.8).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Dat085AddGrowthAndDistributionMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;
    private const int MySqlForeignKeyParentRowError = 1451;

    private readonly MySqlContainerFixture fixture;

    public Dat085AddGrowthAndDistributionMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task AllSevenTablesExist()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name IN ('distribution_settings', 'bot_installations', 'bot_channel_subscriptions', 'bot_watches', 'newsletter_issues', 'visit_counters', 'growth_indicator_snapshots')",
            connection);

        Assert.Equal(7L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedDat085AddGrowthAndDistributionIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_Dat085AddGrowthAndDistribution", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData("visit_counters", "visit_date,source_key")]
    [InlineData("growth_indicator_snapshots", "week_start_date,indicator_key")]
    [InlineData("distribution_settings", "setting_name")]
    [InlineData("bot_installations", "identifier")]
    [InlineData("newsletter_issues", "identifier")]
    public async Task PrimaryKeyHasTheDocumentedColumns(string tableName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, "PRIMARY"));
    }

    [Theory]
    [InlineData("bot_installations", "uq_bot_installations_platform_external_identifier", "platform,external_identifier")]
    [InlineData("bot_channel_subscriptions", "uq_bot_channel_subscriptions_platform_channel_subscription_type", "platform,channel_identifier,subscription_type")]
    [InlineData("bot_watches", "ix_bot_watches_platform_chat_identifier", "platform,chat_identifier")]
    [InlineData("bot_watches", "ix_bot_watches_variant_identifier", "variant_identifier")]
    [InlineData("newsletter_issues", "uq_newsletter_issues_issue_date_edition", "issue_date,edition")]
    public async Task IndexHasTheDocumentedColumns(string tableName, string indexName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, indexName));
    }

    [Fact]
    public async Task VisitCountersHaveExactlyTheThreeColumns()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT GROUP_CONCAT(column_name ORDER BY ordinal_position SEPARATOR ',') FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'visit_counters'",
            connection);

        Assert.Equal("visit_date,source_key,visit_count", (string?)await command.ExecuteScalarAsync());
    }

    [Theory]
    [InlineData("bot_installations", "external_identifier")]
    [InlineData("bot_channel_subscriptions", "server_identifier")]
    [InlineData("bot_channel_subscriptions", "channel_identifier")]
    [InlineData("bot_watches", "chat_identifier")]
    [InlineData("visit_counters", "source_key")]
    public async Task ExactMatchColumnsUseTheBinaryCollation(string tableName, string columnName)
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
    [InlineData("newsletter_issues", "body_html", "mediumtext")]
    [InlineData("newsletter_issues", "body_text", "mediumtext")]
    [InlineData("growth_indicator_snapshots", "value", "decimal(20,4)")]
    [InlineData("growth_indicator_snapshots", "target_value", "decimal(20,4)")]
    [InlineData("bot_watches", "threshold_value", "decimal(18,4)")]
    public async Task ColumnHasTheDocumentedType(string tableName, string columnName, string columnType)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT column_type FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);

        Assert.Equal(columnType, (string?)await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task OnlyBotWatchesHasAForeignKeyAndItPointsAtItemVariants()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT GROUP_CONCAT(CONCAT(constraint_name, '>', referenced_table_name, ':', delete_rule) SEPARATOR ',')
            FROM information_schema.referential_constraints
            WHERE constraint_schema = DATABASE() AND table_name IN ('distribution_settings', 'bot_installations', 'bot_channel_subscriptions', 'bot_watches', 'newsletter_issues', 'visit_counters', 'growth_indicator_snapshots')
            """,
            connection);

        Assert.Equal("fk_bot_watches_variant_identifier>item_variants:RESTRICT", (string?)await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task ADistributionPostInsertedWithoutALanguageCodeReadsBackEnglish()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var insert = new MySqlCommand(
            """
            INSERT INTO distribution_posts
                (created_at_utc, post_type, channel_name, text, scheduled_at_utc, state, approval_state, attempt_count, deduplication_key)
            VALUES
                (UTC_TIMESTAMP(), 'DailyIndexClose', 'Telegram', 'Probe', UTC_TIMESTAMP(), 'Draft', 'NotRequired', 0, 'dat085-probe')
            """,
            connection,
            transaction);
        await insert.ExecuteNonQueryAsync();

        await using var read = new MySqlCommand(
            "SELECT language_code, hold_notified_at_utc FROM distribution_posts WHERE deduplication_key = 'dat085-probe'",
            connection,
            transaction);
        await using var reader = await read.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal("en", reader.GetString(0));
        Assert.True(reader.IsDBNull(1));
        await reader.CloseAsync();
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ASecondInstallationWithTheSamePlatformAndExternalIdentifierIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertInstallationAsync(connection, transaction, "Discord", "1234567890");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertInstallationAsync(connection, transaction, "Discord", "1234567890"));

        Assert.Equal(MySqlDuplicateEntryError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task TheSameExternalIdentifierOnAnotherPlatformIsAccepted()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertInstallationAsync(connection, transaction, "Discord", "1234567890");

        await InsertInstallationAsync(connection, transaction, "Telegram", "1234567890");

        await using var count = new MySqlCommand("SELECT COUNT(*) FROM bot_installations", connection, transaction);
        Assert.Equal(2L, Convert.ToInt64(await count.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ASecondIssueWithTheSameDateAndEditionIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertIssueAsync(connection, transaction, "2027-01-03", "Weekly");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertIssueAsync(connection, transaction, "2027-01-03", "Weekly"));

        Assert.Equal(MySqlDuplicateEntryError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task DeletingAVariantThatHasAWatchIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var variantIdentifier = await InsertVariantAsync(connection, transaction);
        await using (var insertWatch = new MySqlCommand(
            """
            INSERT INTO bot_watches (created_at_utc, platform, chat_identifier, variant_identifier, condition_type, threshold_value)
            VALUES (UTC_TIMESTAMP(), 'Telegram', '42', @variant, 'PriceBelow', 10.5000)
            """,
            connection,
            transaction))
        {
            insertWatch.Parameters.AddWithValue("@variant", variantIdentifier);
            await insertWatch.ExecuteNonQueryAsync();
        }

        await using var delete = new MySqlCommand("DELETE FROM item_variants WHERE identifier = @variant", connection, transaction);
        delete.Parameters.AddWithValue("@variant", variantIdentifier);
        var exception = await Assert.ThrowsAsync<MySqlException>(() => delete.ExecuteNonQueryAsync());

        Assert.Equal(MySqlForeignKeyParentRowError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    private static async Task InsertInstallationAsync(MySqlConnection connection, MySqlTransaction transaction, string platform, string externalIdentifier)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO bot_installations (created_at_utc, platform, external_identifier, installed_at_utc, last_active_at_utc)
            VALUES (UTC_TIMESTAMP(), @platform, @externalIdentifier, UTC_TIMESTAMP(), UTC_TIMESTAMP())
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@platform", platform);
        command.Parameters.AddWithValue("@externalIdentifier", externalIdentifier);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InsertIssueAsync(MySqlConnection connection, MySqlTransaction transaction, string issueDate, string edition)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO newsletter_issues (created_at_utc, issue_date, edition, subject, body_html, body_text, state)
            VALUES (UTC_TIMESTAMP(), @issueDate, @edition, 'Probe', '<p>Probe</p>', 'Probe', 'Draft')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@issueDate", issueDate);
        command.Parameters.AddWithValue("@edition", edition);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> InsertVariantAsync(MySqlConnection connection, MySqlTransaction transaction)
    {
        await using var insertItem = new MySqlCommand(
            """
            INSERT INTO items (game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            VALUES (1, 1, CONCAT('probe-item-', UUID_SHORT()), 'Probe item', CONCAT('probe-item-', UUID_SHORT()), 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP())
            """,
            connection,
            transaction);
        await insertItem.ExecuteNonQueryAsync();
        var itemIdentifier = insertItem.LastInsertedId;

        await using var insertVariant = new MySqlCommand(
            """
            INSERT INTO item_variants (item_identifier, game_identifier, slug, label, sort_order, status, created_at_utc)
            VALUES (@item, 1, 'default', 'Default', 1, 'Active', UTC_TIMESTAMP())
            """,
            connection,
            transaction);
        insertVariant.Parameters.AddWithValue("@item", itemIdentifier);
        await insertVariant.ExecuteNonQueryAsync();
        return insertVariant.LastInsertedId;
    }

    private async Task<string?> ReadIndexColumnsAsync(string tableName, string indexName)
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
        return (await command.ExecuteScalarAsync()) as string;
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }
}
