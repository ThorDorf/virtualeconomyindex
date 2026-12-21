using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Dat088AddSourceHistory;

/// <summary>
/// The migration <c>Dat088AddSourceHistory</c> applied to an empty MySQL 8.4 container (DAT-088 step 5).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Dat088AddSourceHistoryMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;
    private const int MySqlForeignKeyParentRowError = 1451;

    private readonly MySqlContainerFixture fixture;

    public Dat088AddSourceHistoryMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task BothTablesExist()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name IN ('source_price_daily', 'source_sales_statistics')",
            connection);

        Assert.Equal(2L, Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedDat088AddSourceHistoryIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_Dat088AddSourceHistory", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData("source_price_daily", "PRIMARY", "variant_identifier,source_name,price_date,price_kind")]
    [InlineData("source_sales_statistics", "PRIMARY", "variant_identifier,source_name,window_days")]
    [InlineData("source_price_daily", "ix_source_price_daily_source_name_price_date", "source_name,price_date")]
    public async Task KeysAndIndexesHaveTheDocumentedColumns(string tableName, string indexName, string columns)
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

        Assert.Equal(columns, (await command.ExecuteScalarAsync()) as string);
    }

    [Fact]
    public async Task ReferencePriceDailyHasTheHistoryBasisColumnWithDefaultArchive()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT column_type, is_nullable, column_default FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'reference_price_daily' AND column_name = 'history_basis'
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("varchar(16)", reader.GetString(0));
        Assert.Equal("NO", reader.GetString(1));
        Assert.Equal("Archive", reader.GetString(2));
    }

    [Fact]
    public async Task AnExistingReferencePriceDailyRowReadsBackAsArchive()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var variantIdentifier = await InsertVariantAsync(connection, transaction);

        // A row written without the new column, as every row that exists before the migration.
        await using var insert = new MySqlCommand(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, marketplace_count, total_quantity, listed_value) VALUES (@variant, '2026-12-01', 1, 1, 1)",
            connection,
            transaction);
        insert.Parameters.AddWithValue("@variant", variantIdentifier);
        await insert.ExecuteNonQueryAsync();

        await using var select = new MySqlCommand(
            "SELECT history_basis FROM reference_price_daily WHERE variant_identifier = @variant",
            connection,
            transaction);
        select.Parameters.AddWithValue("@variant", variantIdentifier);
        Assert.Equal("Archive", (string?)await select.ExecuteScalarAsync());

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task ASecondSourcePriceDailyRowWithTheSameKeyIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var variantIdentifier = await InsertVariantAsync(connection, transaction);
        await InsertSourcePriceAsync(connection, transaction, variantIdentifier);

        var exception = await Assert.ThrowsAsync<MySqlException>(() => InsertSourcePriceAsync(connection, transaction, variantIdentifier));

        Assert.Equal(MySqlDuplicateEntryError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task DeletingAVariantThatHasASourcePriceDailyRowIsRejected()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var variantIdentifier = await InsertVariantAsync(connection, transaction);
        await InsertSourcePriceAsync(connection, transaction, variantIdentifier);

        await using var delete = new MySqlCommand("DELETE FROM item_variants WHERE identifier = @variant", connection, transaction);
        delete.Parameters.AddWithValue("@variant", variantIdentifier);
        var exception = await Assert.ThrowsAsync<MySqlException>(() => delete.ExecuteNonQueryAsync());

        Assert.Equal(MySqlForeignKeyParentRowError, (int)exception.ErrorCode);
        await transaction.RollbackAsync();
    }

    private static async Task InsertSourcePriceAsync(MySqlConnection connection, MySqlTransaction transaction, long variantIdentifier)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
            VALUES (@variant, 'ProbeSource', '2026-12-01', 'MedianSale', 12.3400, 'USD', 5, UTC_TIMESTAMP())
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@variant", variantIdentifier);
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

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }
}
