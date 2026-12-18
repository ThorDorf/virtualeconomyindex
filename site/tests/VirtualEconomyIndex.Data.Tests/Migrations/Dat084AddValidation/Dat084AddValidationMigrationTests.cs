using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Dat084AddValidation;

/// <summary>
/// The migration <c>Dat084AddValidation</c> applied to an empty MySQL 8.4 container (DAT-084 step 5, data model section 2.7).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Dat084AddValidationMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;

    private readonly MySqlContainerFixture fixture;

    public Dat084AddValidationMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task BothTablesExist()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name IN ('validation_event_counts', 'validation_sign_ups')",
            connection);

        Assert.Equal(2L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedDat084AddValidationIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_Dat084AddValidation", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EventCountsHaveTheFourColumnPrimaryKeyInOrder()
    {
        Assert.Equal("event_date,experiment_key,arm_key,event_name", await ReadIndexColumnsAsync("validation_event_counts", "PRIMARY"));
    }

    [Theory]
    [InlineData("validation_sign_ups", "uq_validation_sign_ups_experiment_key_normalized_email", "experiment_key,normalized_email")]
    [InlineData("validation_sign_ups", "ix_validation_sign_ups_delete_after_utc", "delete_after_utc")]
    public async Task IndexHasTheDocumentedColumns(string tableName, string indexName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, indexName));
    }

    [Theory]
    [InlineData("validation_event_counts", "experiment_key")]
    [InlineData("validation_event_counts", "arm_key")]
    [InlineData("validation_event_counts", "event_name")]
    [InlineData("validation_sign_ups", "experiment_key")]
    [InlineData("validation_sign_ups", "arm_key")]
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

    [Fact]
    public async Task NeitherTableHasAnAddressCookieOrUserColumn()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT COUNT(*) FROM information_schema.columns
            WHERE table_schema = DATABASE()
              AND table_name IN ('validation_event_counts', 'validation_sign_ups')
              AND (column_name LIKE '%address%' OR column_name LIKE '%cookie%' OR column_name LIKE '%user%')
            """,
            connection);

        Assert.Equal(0L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task NeitherTableHasAForeignKey()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT COUNT(*) FROM information_schema.table_constraints
            WHERE table_schema = DATABASE() AND constraint_type = 'FOREIGN KEY'
              AND table_name IN ('validation_event_counts', 'validation_sign_ups')
            """,
            connection);

        Assert.Equal(0L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task IncrementingTheSameKeyTwiceLeavesOneRowWithCountTwo()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await using var increment = new MySqlCommand(
                """
                INSERT INTO validation_event_counts (event_date, experiment_key, arm_key, event_name, event_count)
                VALUES ('2027-01-01', 'sample-experiment', 'arm-a', 'exposure', 1)
                ON DUPLICATE KEY UPDATE event_count = event_count + 1
                """,
                connection,
                transaction);
            await increment.ExecuteNonQueryAsync();
        }

        await using var read = new MySqlCommand(
            "SELECT COUNT(*), MAX(event_count) FROM validation_event_counts WHERE experiment_key = 'sample-experiment'",
            connection,
            transaction);
        await using var reader = await read.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.Equal(2L, reader.GetInt64(1));
        await reader.CloseAsync();
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ASecondSignUpWithTheSameExperimentAndEmailIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertSignUpAsync(connection, transaction, "sample-experiment", "PERSON@EXAMPLE.TEST");

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertSignUpAsync(connection, transaction, "sample-experiment", "PERSON@EXAMPLE.TEST"));

        Assert.Equal(MySqlDuplicateEntryError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task TheSameEmailUnderAnotherExperimentIsAccepted()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertSignUpAsync(connection, transaction, "sample-experiment", "PERSON@EXAMPLE.TEST");

        await InsertSignUpAsync(connection, transaction, "other-experiment", "PERSON@EXAMPLE.TEST");

        await using var count = new MySqlCommand("SELECT COUNT(*) FROM validation_sign_ups", connection, transaction);
        Assert.Equal(2L, Convert.ToInt64(await count.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
        await transaction.RollbackAsync();
    }

    private static async Task InsertSignUpAsync(MySqlConnection connection, MySqlTransaction transaction, string experimentKey, string normalizedEmail)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO validation_sign_ups
                (experiment_key, arm_key, normalized_email, choice_keys, page_type, created_at_utc, delete_after_utc)
            VALUES
                (@experimentKey, 'arm-a', @normalizedEmail, NULL, 'Item', '2027-01-01 12:00:00', '2028-01-01 12:00:00')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@experimentKey", experimentKey);
        command.Parameters.AddWithValue("@normalizedEmail", normalizedEmail);
        await command.ExecuteNonQueryAsync();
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
