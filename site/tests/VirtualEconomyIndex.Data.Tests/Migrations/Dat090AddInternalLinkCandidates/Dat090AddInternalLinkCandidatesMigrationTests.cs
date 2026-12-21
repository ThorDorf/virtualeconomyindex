using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Dat090AddInternalLinkCandidates;

/// <summary>
/// The migration <c>Dat090AddInternalLinkCandidates</c> applied to an empty MySQL 8.4 container (DAT-090 step 4).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Dat090AddInternalLinkCandidatesMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;

    private readonly MySqlContainerFixture fixture;

    public Dat090AddInternalLinkCandidatesMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task TheTableExists()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = 'internal_link_candidates'",
            connection);

        Assert.Equal(1L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedDat090AddInternalLinkCandidatesIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_Dat090AddInternalLinkCandidates", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task ThePrimaryKeyHasTheDocumentedColumns()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT GROUP_CONCAT(column_name ORDER BY seq_in_index SEPARATOR ',')
            FROM information_schema.statistics
            WHERE table_schema = DATABASE() AND table_name = 'internal_link_candidates' AND index_name = 'PRIMARY'
            """,
            connection);

        Assert.Equal("job_run_identifier,source_page_identifier,target_url_path", (await command.ExecuteScalarAsync()) as string);
    }

    [Fact]
    public async Task TheTableHasNoForeignKeys()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.table_constraints WHERE table_schema = DATABASE() AND table_name = 'internal_link_candidates' AND constraint_type = 'FOREIGN KEY'",
            connection);

        Assert.Equal(0L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task TheColumnsAreTypedLikeInternalLinks()
    {
        var staging = await DescribeColumnsAsync("internal_link_candidates");
        var published = await DescribeColumnsAsync("internal_links");

        Assert.Equal(published, staging);
        Assert.Contains("target_url_path varchar(255) NO utf8mb4_0900_bin", staging, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TwoRunsCanHoldTheSameSourceAndTarget()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await InsertAsync(connection, transaction, runIdentifier: 1);
        await InsertAsync(connection, transaction, runIdentifier: 2);

        await using var count = new MySqlCommand(
            "SELECT COUNT(*) FROM internal_link_candidates WHERE source_page_identifier = 7 AND target_url_path = '/probe/target/'",
            connection,
            transaction);
        Assert.Equal(2L, Convert.ToInt64(await count.ExecuteScalarAsync(), CultureInfo.InvariantCulture));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ASecondRowWithTheSameRunSourceAndTargetIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertAsync(connection, transaction, runIdentifier: 1);

        var exception = await Assert.ThrowsAsync<MySqlException>(() => InsertAsync(connection, transaction, runIdentifier: 1));

        Assert.Equal(MySqlDuplicateEntryError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    private async Task<string?> DescribeColumnsAsync(string tableName)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT GROUP_CONCAT(CONCAT(column_name, ' ', column_type, ' ', is_nullable, ' ', IFNULL(collation_name, '-')) ORDER BY column_name SEPARATOR '; ')
            FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name <> 'job_run_identifier'
            """,
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        return (string?)await command.ExecuteScalarAsync();
    }

    private static async Task InsertAsync(MySqlConnection connection, MySqlTransaction transaction, long runIdentifier)
    {
        await using var insert = new MySqlCommand(
            """
            INSERT INTO internal_link_candidates (job_run_identifier, source_page_identifier, target_url_path, target_status, link_count)
            VALUES (@run, 7, '/probe/target/', 'NotFound', 1)
            """,
            connection,
            transaction);
        insert.Parameters.AddWithValue("@run", runIdentifier);
        await insert.ExecuteNonQueryAsync();
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }
}
