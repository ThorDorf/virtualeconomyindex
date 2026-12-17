using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchSiteOperations;

/// <summary>
/// The migration <c>LaunchSiteOperations</c> applied to an empty MySQL 8.4 container (DAT-012 step 6, data model section 6).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LaunchSiteOperationsMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;

    private static readonly string[] TableNames =
    [
        "release_cohorts",
        "page_index_states",
        "search_documents",
        "content_pages",
        "game_updates",
        "game_update_entities",
        "internal_links",
        "link_graph_reports",
        "crawler_hits_daily",
        "indexation_checks",
        "job_runs",
        "job_state",
        "application_log",
        "connector_health",
        "cache_invalidation_events",
        "distribution_posts",
        "operational_flags",
    ];

    private static readonly int[] ExpectedSizeLimits = [300, 1500, 5000, 10000, 20000];

    private static readonly int[] ExpectedCohortNumbers = [1, 2, 3, 4, 5];

    private readonly MySqlContainerFixture fixture;

    public LaunchSiteOperationsMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task AllSeventeenTablesExist()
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

        Assert.Equal(17, TableNames.Length);
        Assert.All(TableNames, tableName => Assert.Contains(tableName, existing));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedLaunchSiteOperationsIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_LaunchSiteOperations", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    [Theory]
    [InlineData("job_state", "PRIMARY", "job_name")]
    [InlineData("application_log", "ix_application_log_logged_at_utc", "logged_at_utc")]
    [InlineData("connector_health", "PRIMARY", "connector_name")]
    [InlineData("operational_flags", "PRIMARY", "flag_name")]
    [InlineData("link_graph_reports", "PRIMARY", "report_date")]
    [InlineData("crawler_hits_daily", "PRIMARY", "hit_date,crawler_name,page_type,status_code")]
    [InlineData("game_update_entities", "PRIMARY", "game_update_identifier,entity_type,entity_identifier")]
    [InlineData("internal_links", "PRIMARY", "source_page_identifier,target_url_path")]
    [InlineData("job_runs", "ix_job_runs_job_name_started_at_utc", "job_name,started_at_utc")]
    [InlineData("page_index_states", "ix_page_index_states_page_type_entity_identifier", "page_type,entity_identifier")]
    [InlineData("page_index_states", "ix_page_index_states_state_sitemap_file_name", "state,sitemap_file_name")]
    [InlineData("page_index_states", "ix_page_index_states_cohort_identifier_search_engine_is_indexed", "cohort_identifier,search_engine_is_indexed")]
    [InlineData("search_documents", "ix_search_documents_title", "title")]
    [InlineData("game_updates", "ix_game_updates_game_identifier_published_at_utc", "game_identifier,published_at_utc")]
    [InlineData("game_update_entities", "ix_game_update_entities_entity_type_entity_identifier", "entity_type,entity_identifier")]
    [InlineData("internal_links", "ix_internal_links_target_page_identifier", "target_page_identifier")]
    [InlineData("distribution_posts", "ix_distribution_posts_state_scheduled_at_utc", "state,scheduled_at_utc")]
    [InlineData("distribution_posts", "ix_distribution_posts_channel_name_sent_at_utc", "channel_name,sent_at_utc")]
    [InlineData("release_cohorts", "uq_release_cohorts_cohort_number", "cohort_number")]
    [InlineData("page_index_states", "uq_page_index_states_url_path", "url_path")]
    [InlineData("search_documents", "uq_search_documents_document_type_entity_identifier", "document_type,entity_identifier")]
    [InlineData("content_pages", "uq_content_pages_source_path", "source_path")]
    [InlineData("content_pages", "uq_content_pages_url_path", "url_path")]
    [InlineData("game_updates", "uq_game_updates_game_identifier_source_name_source_key", "game_identifier,source_name,source_key")]
    [InlineData("game_updates", "uq_game_updates_game_identifier_slug", "game_identifier,slug")]
    [InlineData("indexation_checks", "uq_indexation_checks_cohort_identifier_check_date", "cohort_identifier,check_date")]
    [InlineData("distribution_posts", "uq_distribution_posts_deduplication_key", "deduplication_key")]
    public async Task IndexHasTheDocumentedColumns(string tableName, string indexName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, indexName));
    }

    [Fact]
    public async Task FullTextIndexOnTitleAndSearchTextUsesTheNgramParser()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT GROUP_CONCAT(column_name ORDER BY seq_in_index SEPARATOR ','), MIN(index_type)
            FROM information_schema.statistics
            WHERE table_schema = DATABASE() AND table_name = 'search_documents' AND index_name = 'ft_search_documents_title_search_text'
            """,
            connection);
        await using (var reader = await command.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.Equal("title,search_text", reader.GetString(0));
            Assert.Equal("FULLTEXT", reader.GetString(1));
        }

        await using var showCommand = new MySqlCommand("SHOW CREATE TABLE search_documents", connection);
        await using var showReader = await showCommand.ExecuteReaderAsync();
        Assert.True(await showReader.ReadAsync());
        var createStatement = showReader.GetString(1);
        Assert.Contains("FULLTEXT KEY `ft_search_documents_title_search_text` (`title`,`search_text`)", createStatement, StringComparison.Ordinal);
        Assert.Contains("WITH PARSER `ngram`", createStatement, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FullTextSearchFindsAFragmentOfTheTitle()
    {
        // InnoDB makes a row visible to full-text search only after commit, so this test commits and then deletes its row.
        await using var connection = await OpenConnectionAsync();
        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO search_documents (created_at_utc, document_type, entity_identifier, title, search_text, url_path, popularity_score)
            VALUES (UTC_TIMESTAMP(), 'Item', 900001, 'AK-47 | Redline', 'ak-47 redline rifle', '/cs2/items/ak-47-redline/', 100)
            """,
            connection));
        try
        {
            var count = await ScalarAndDisposeAsync(new MySqlCommand(
                "SELECT COUNT(*) FROM search_documents WHERE MATCH(title, search_text) AGAINST('redl' IN BOOLEAN MODE)",
                connection));

            Assert.Equal(1, count);
        }
        finally
        {
            await ExecuteAndDisposeAsync(new MySqlCommand(
                "DELETE FROM search_documents WHERE document_type = 'Item' AND entity_identifier = 900001",
                connection));
        }
    }

    [Fact]
    public async Task PageIndexStatesHasThirtyOneColumnsBesidesIdentifierAndCreatedAt()
    {
        var count = await CountAsync(new MySqlCommand(
            """
            SELECT COUNT(*) FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'page_index_states'
              AND column_name NOT IN ('identifier', 'created_at_utc')
            """));

        Assert.Equal(31, count);
    }

    [Fact]
    public async Task ASecondPageIndexStateWithTheSameUrlPathFails()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertPageIndexStateAsync(connection, transaction, "/probe/duplicate/");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertPageIndexStateAsync(connection, transaction, "/probe/duplicate/"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_page_index_states_url_path", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task UrlPathsDifferingOnlyInCaseAreDistinctBecauseOfTheBinaryCollation()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await InsertPageIndexStateAsync(connection, transaction, "/probe/case/");
        await InsertPageIndexStateAsync(connection, transaction, "/probe/CASE/");

        Assert.Equal(2, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM page_index_states WHERE url_path LIKE '/probe/%case/' OR url_path = '/probe/CASE/'",
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData("page_index_states", "url_path")]
    [InlineData("search_documents", "url_path")]
    [InlineData("content_pages", "source_path")]
    [InlineData("content_pages", "url_path")]
    [InlineData("content_pages", "content_hash")]
    [InlineData("game_updates", "source_key")]
    [InlineData("game_updates", "slug")]
    [InlineData("internal_links", "target_url_path")]
    [InlineData("distribution_posts", "deduplication_key")]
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

    [Fact]
    public async Task ReleaseCohortsAreSeededWithTheSizeLimitsOfSeoTwo()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT identifier, cohort_number, size_limit, status, page_count, indexed_page_count, indexed_share, created_at_utc FROM release_cohorts ORDER BY cohort_number",
            connection);
        var rows = new List<(int Identifier, int CohortNumber, int SizeLimit, string Status, int PageCount, int IndexedPageCount, decimal IndexedShare, DateTime CreatedAtUtc)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                rows.Add((reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetString(3), reader.GetInt32(4), reader.GetInt32(5), reader.GetDecimal(6), reader.GetDateTime(7)));
            }
        }

        Assert.Equal(5, rows.Count);
        Assert.Equal(ExpectedSizeLimits, rows.Select(row => row.SizeLimit));
        Assert.Equal(ExpectedCohortNumbers, rows.Select(row => row.CohortNumber));
        Assert.Equal(rows.Select(row => row.CohortNumber), rows.Select(row => row.Identifier));
        Assert.All(rows, row =>
        {
            Assert.Equal("Planned", row.Status);
            Assert.Equal(0, row.PageCount);
            Assert.Equal(0, row.IndexedPageCount);
            Assert.Equal(0m, row.IndexedShare);
            Assert.Equal(new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Unspecified), row.CreatedAtUtc);
        });
    }

    [Fact]
    public async Task OperationalFlagsHoldsTheDistributionPausedFlagNotSet()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT is_set, updated_at_utc, updated_by FROM operational_flags WHERE flag_name = 'DistributionPaused'",
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal(0, reader.GetInt32(0));
        Assert.Equal(new DateTime(2026, 12, 16, 0, 0, 0), reader.GetDateTime(1));
        Assert.Equal("Migration", reader.GetString(2));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task ASecondGameUpdateWithTheSameGameSourceNameAndSourceKeyFails()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertGameUpdateAsync(connection, transaction, "duplicate-source-key", "first-slug");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertGameUpdateAsync(connection, transaction, "duplicate-source-key", "second-slug"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_game_updates_game_identifier_source_name_source_key", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task DeletingAPageIndexStateRemovesItsInternalLinks()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertPageIndexStateAsync(connection, transaction, "/probe/source/");
        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO internal_links (source_page_identifier, target_url_path, target_status, link_count)
            SELECT identifier, '/probe/target/', 'NotFound', 2 FROM page_index_states WHERE url_path = '/probe/source/'
            """,
            connection,
            transaction));
        Assert.Equal(1, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM internal_links WHERE target_url_path = '/probe/target/'",
            connection,
            transaction)));

        await ExecuteAndDisposeAsync(new MySqlCommand(
            "DELETE FROM page_index_states WHERE url_path = '/probe/source/'",
            connection,
            transaction));

        Assert.Equal(0, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM internal_links WHERE target_url_path = '/probe/target/'",
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task DeletingTheTargetPageIndexStateSetsTheTargetOfAnInternalLinkToNull()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertPageIndexStateAsync(connection, transaction, "/probe/link-source/");
        await InsertPageIndexStateAsync(connection, transaction, "/probe/link-target/");
        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO internal_links (source_page_identifier, target_url_path, target_page_identifier, target_status, link_count)
            SELECT source.identifier, '/probe/link-target/', target.identifier, 'Available', 1
            FROM page_index_states AS source, page_index_states AS target
            WHERE source.url_path = '/probe/link-source/' AND target.url_path = '/probe/link-target/'
            """,
            connection,
            transaction));

        await ExecuteAndDisposeAsync(new MySqlCommand(
            "DELETE FROM page_index_states WHERE url_path = '/probe/link-target/'",
            connection,
            transaction));

        Assert.Equal(1, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM internal_links WHERE target_url_path = '/probe/link-target/' AND target_page_identifier IS NULL",
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    [Theory]
    [InlineData("page_index_states", "fk_page_index_states_game_identifier", "games", "RESTRICT")]
    [InlineData("page_index_states", "fk_page_index_states_cohort_identifier", "release_cohorts", "RESTRICT")]
    [InlineData("page_index_states", "fk_page_index_states_game_update_identifier", "game_updates", "RESTRICT")]
    [InlineData("game_updates", "fk_game_updates_game_identifier", "games", "RESTRICT")]
    [InlineData("game_updates", "fk_game_updates_content_page_identifier", "content_pages", "RESTRICT")]
    [InlineData("content_pages", "fk_content_pages_game_identifier", "games", "RESTRICT")]
    [InlineData("search_documents", "fk_search_documents_game_identifier", "games", "RESTRICT")]
    [InlineData("indexation_checks", "fk_indexation_checks_cohort_identifier", "release_cohorts", "RESTRICT")]
    [InlineData("game_update_entities", "fk_game_update_entities_game_update_identifier", "game_updates", "CASCADE")]
    [InlineData("internal_links", "fk_internal_links_source_page_identifier", "page_index_states", "CASCADE")]
    [InlineData("internal_links", "fk_internal_links_target_page_identifier", "page_index_states", "SET NULL")]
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
    [InlineData("application_log")]
    [InlineData("job_runs")]
    [InlineData("job_state")]
    [InlineData("connector_health")]
    [InlineData("cache_invalidation_events")]
    [InlineData("distribution_posts")]
    [InlineData("operational_flags")]
    [InlineData("crawler_hits_daily")]
    [InlineData("link_graph_reports")]
    public async Task OperationsAndStatisticsTablesHaveNoForeignKey(string tableName)
    {
        Assert.Equal(0, await CountAsync(
            new MySqlCommand("SELECT COUNT(*) FROM information_schema.referential_constraints WHERE constraint_schema = DATABASE() AND table_name = @tableName"),
            tableName));
    }

    [Fact]
    public async Task DistributionPostsDoesNotYetHaveTheColumnsOfTheLaterMigration()
    {
        Assert.Equal(0, await CountAsync(new MySqlCommand(
            """
            SELECT COUNT(*) FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'distribution_posts'
              AND column_name IN ('language_code', 'hold_notified_at_utc')
            """)));
    }

    [Theory]
    [InlineData("page_index_states", "demand_score", "decimal(7,6)", "YES")]
    [InlineData("page_index_states", "click_depth", "tinyint", "YES")]
    [InlineData("page_index_states", "state", "varchar(16)", "NO")]
    [InlineData("page_index_states", "page_type", "varchar(32)", "NO")]
    [InlineData("page_index_states", "passes_data_quality", "tinyint(1)", "NO")]
    [InlineData("page_index_states", "search_engine_is_indexed", "tinyint(1)", "YES")]
    [InlineData("page_index_states", "data_quality_failed_since_date", "date", "YES")]
    [InlineData("page_index_states", "content_changed_at_utc", "datetime", "NO")]
    [InlineData("page_index_states", "cohort_identifier", "smallint", "YES")]
    [InlineData("release_cohorts", "indexed_share", "decimal(5,4)", "NO")]
    [InlineData("indexation_checks", "indexed_share", "decimal(5,4)", "NO")]
    [InlineData("indexation_checks", "crawler_error_share", "decimal(5,4)", "YES")]
    [InlineData("indexation_checks", "passes_core_web_vitals", "tinyint(1)", "YES")]
    [InlineData("indexation_checks", "check_date", "date", "NO")]
    [InlineData("search_documents", "search_text", "varchar(1000)", "NO")]
    [InlineData("content_pages", "content_hash", "char(64)", "NO")]
    [InlineData("content_pages", "published_on", "date", "YES")]
    [InlineData("game_updates", "index_value_before", "decimal(18,4)", "YES")]
    [InlineData("game_update_entities", "first_observed_price", "decimal(18,4)", "YES")]
    [InlineData("internal_links", "link_count", "smallint", "NO")]
    [InlineData("internal_links", "target_page_identifier", "int", "YES")]
    [InlineData("crawler_hits_daily", "status_code", "smallint", "NO")]
    [InlineData("crawler_hits_daily", "response_bytes", "bigint", "NO")]
    [InlineData("job_runs", "identifier", "bigint", "NO")]
    [InlineData("job_runs", "error_text", "text", "YES")]
    [InlineData("job_state", "saved_state", "text", "YES")]
    [InlineData("job_state", "has_pending_work", "tinyint(1)", "NO")]
    [InlineData("application_log", "logged_at_utc", "datetime(6)", "NO")]
    [InlineData("application_log", "message", "text", "NO")]
    [InlineData("application_log", "job_run_identifier", "bigint", "YES")]
    [InlineData("connector_health", "last_status_code", "smallint", "YES")]
    [InlineData("connector_health", "circuit_state", "varchar(16)", "NO")]
    [InlineData("cache_invalidation_events", "purges_edge", "tinyint(1)", "NO")]
    [InlineData("distribution_posts", "attempt_count", "tinyint", "NO")]
    [InlineData("distribution_posts", "deduplication_key", "varchar(190)", "NO")]
    [InlineData("distribution_posts", "text", "varchar(1000)", "NO")]
    [InlineData("operational_flags", "updated_by", "varchar(64)", "NO")]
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

    private static Task InsertPageIndexStateAsync(MySqlConnection connection, MySqlTransaction transaction, string urlPath)
    {
        return ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO page_index_states (created_at_utc, page_type, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
            VALUES (UTC_TIMESTAMP(), 'Static', @urlPath, 'NoIndex', 0, 0, UTC_TIMESTAMP())
            """,
            connection,
            transaction)
        {
            Parameters = { new MySqlParameter("@urlPath", urlPath) },
        });
    }

    private static Task InsertGameUpdateAsync(MySqlConnection connection, MySqlTransaction transaction, string sourceKey, string slug)
    {
        return ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO game_updates (created_at_utc, game_identifier, update_type, source_name, source_key, title, slug, published_at_utc, detected_at_utc, status)
            VALUES (UTC_TIMESTAMP(), 1, 'GameUpdate', 'SteamNewsFeed', @sourceKey, 'Probe update', @slug, UTC_TIMESTAMP(), UTC_TIMESTAMP(), 'Detected')
            """,
            connection,
            transaction)
        {
            Parameters = { new MySqlParameter("@sourceKey", sourceKey), new MySqlParameter("@slug", slug) },
        });
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }

    private async Task<string> ReadIndexColumnsAsync(string tableName, string indexName)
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
        return Convert.ToString(result, CultureInfo.InvariantCulture)!;
    }

    /// <summary>Runs a count query with an optional <c>@tableName</c> parameter on a new connection.</summary>
    private async Task<int> CountAsync(MySqlCommand command, string? tableName = null)
    {
        await using var connection = await OpenConnectionAsync();
        command.Connection = connection;
        if (tableName is not null)
        {
            command.Parameters.AddWithValue("@tableName", tableName);
        }

        return await ScalarAndDisposeAsync(command);
    }

    private static async Task<int> ScalarAndDisposeAsync(MySqlCommand command)
    {
        await using (command)
        {
            return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        }
    }

    private static async Task ExecuteAndDisposeAsync(MySqlCommand command)
    {
        await using (command)
        {
            await command.ExecuteNonQueryAsync();
        }
    }
}
