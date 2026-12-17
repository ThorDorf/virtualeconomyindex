using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchMarketData;

/// <summary>
/// The migration <c>LaunchMarketData</c> applied to an empty MySQL 8.4 container (DAT-011 step 5, data model section 6).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LaunchMarketDataMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;

    private static readonly string[] TableNames =
    [
        "marketplaces",
        "marketplace_listing_summaries",
        "price_observations",
        "price_rollups_hourly",
        "price_rollups_daily",
        "reference_prices",
        "reference_price_hourly",
        "reference_price_daily",
        "exchange_rates",
        "indexes",
        "index_constituents",
        "index_values",
        "movers_snapshots",
        "market_capitalisation_snapshots",
    ];

    private readonly MySqlContainerFixture fixture;

    public LaunchMarketDataMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public static TheoryData<string> HighVolumePriceTables => new()
    {
        "price_observations",
        "price_rollups_hourly",
        "price_rollups_daily",
        "reference_price_hourly",
    };

    [Fact]
    public async Task AllFourteenTablesExist()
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

        Assert.Equal(14, TableNames.Length);
        Assert.All(TableNames, tableName => Assert.Contains(tableName, existing));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedLaunchMarketDataIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_LaunchMarketData", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(HighVolumePriceTables))]
    public async Task HighVolumePriceTableIsNotPartitioned(string tableName)
    {
        var partitionCount = await CountAsync(
            new MySqlCommand("SELECT COUNT(*) FROM information_schema.partitions WHERE table_schema = DATABASE() AND table_name = @tableName AND partition_name IS NOT NULL"),
            tableName);

        Assert.Equal(0, partitionCount);
        Assert.Equal(1, await CountAsync(
            new MySqlCommand("SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = @tableName AND create_options NOT LIKE '%partitioned%'"),
            tableName));
    }

    [Theory]
    [MemberData(nameof(HighVolumePriceTables))]
    public async Task HighVolumePriceTableHasNoForeignKey(string tableName)
    {
        var constraintCount = await CountAsync(
            new MySqlCommand("SELECT COUNT(*) FROM information_schema.referential_constraints WHERE constraint_schema = DATABASE() AND (table_name = @tableName OR referenced_table_name = @tableName)"),
            tableName);

        Assert.Equal(0, constraintCount);
    }

    [Fact]
    public async Task ShowCreateTableOfPriceObservationsHasNoPartitionAndNoForeignKey()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand("SHOW CREATE TABLE price_observations", connection);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        var createStatement = reader.GetString(1);
        Assert.DoesNotContain("PARTITION BY", createStatement, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("FOREIGN KEY", createStatement, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PRIMARY KEY (`variant_identifier`,`marketplace_identifier`,`observed_at_utc`)", createStatement, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("price_observations", "ix_price_observations_observed_at_utc", "observed_at_utc")]
    [InlineData("price_rollups_hourly", "ix_price_rollups_hourly_bucket_start_utc", "bucket_start_utc")]
    [InlineData("price_rollups_daily", "ix_price_rollups_daily_bucket_date", "bucket_date")]
    [InlineData("reference_price_hourly", "ix_reference_price_hourly_bucket_start_utc", "bucket_start_utc")]
    [InlineData("reference_price_daily", "ix_reference_price_daily_price_date", "price_date")]
    [InlineData("marketplace_listing_summaries", "ix_marketplace_listing_summaries_marketplace_last_seen", "marketplace_identifier,last_seen_at_utc")]
    [InlineData("marketplace_listing_summaries", "ix_marketplace_listing_summaries_last_changed_at_utc", "last_changed_at_utc")]
    [InlineData("index_constituents", "ix_index_constituents_index_identifier_effective_to_date", "index_identifier,effective_to_date")]
    [InlineData("marketplace_listing_summaries", "PRIMARY", "variant_identifier,marketplace_identifier")]
    [InlineData("reference_prices", "PRIMARY", "variant_identifier")]
    [InlineData("reference_price_hourly", "PRIMARY", "variant_identifier,bucket_start_utc")]
    [InlineData("reference_price_daily", "PRIMARY", "variant_identifier,price_date")]
    [InlineData("price_rollups_hourly", "PRIMARY", "variant_identifier,marketplace_identifier,bucket_start_utc")]
    [InlineData("price_rollups_daily", "PRIMARY", "variant_identifier,marketplace_identifier,bucket_date")]
    [InlineData("exchange_rates", "PRIMARY", "currency_identifier,rate_date")]
    [InlineData("index_constituents", "PRIMARY", "index_identifier,effective_from_date,variant_identifier")]
    [InlineData("index_values", "PRIMARY", "index_identifier,granularity,period_start_utc")]
    [InlineData("market_capitalisation_snapshots", "PRIMARY", "scope_type,scope_identifier,snapshot_at_utc")]
    public async Task IndexHasTheDocumentedColumns(string tableName, string indexName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, indexName));
    }

    [Theory]
    [InlineData("marketplaces", "uq_marketplaces_connector_name", "connector_name")]
    [InlineData("marketplaces", "uq_marketplaces_slug", "slug")]
    [InlineData("indexes", "uq_indexes_slug", "slug")]
    [InlineData("indexes", "uq_indexes_configuration_key", "configuration_key")]
    [InlineData("movers_snapshots", "uq_movers_snapshots_game_window_direction_position", "game_identifier,window_key,direction,position")]
    public async Task UniqueKeyExists(string tableName, string indexName, string columns)
    {
        Assert.Equal(columns, await ReadIndexColumnsAsync(tableName, indexName));
        Assert.Equal(0, await CountAsync(
            new MySqlCommand("SELECT MAX(non_unique) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = @tableName AND index_name = @indexName"),
            tableName,
            indexName));
    }

    [Theory]
    [InlineData("marketplace_variant_mappings", "fk_marketplace_variant_mappings_marketplace_identifier", "marketplaces")]
    [InlineData("marketplaces", "fk_marketplaces_quote_currency_identifier", "currencies")]
    [InlineData("marketplace_listing_summaries", "fk_marketplace_listing_summaries_variant_identifier", "item_variants")]
    [InlineData("marketplace_listing_summaries", "fk_marketplace_listing_summaries_marketplace_identifier", "marketplaces")]
    [InlineData("reference_prices", "fk_reference_prices_variant_identifier", "item_variants")]
    [InlineData("reference_prices", "fk_reference_prices_lowest_marketplace_identifier", "marketplaces")]
    [InlineData("reference_price_daily", "fk_reference_price_daily_variant_identifier", "item_variants")]
    [InlineData("exchange_rates", "fk_exchange_rates_currency_identifier", "currencies")]
    [InlineData("indexes", "fk_indexes_game_identifier", "games")]
    [InlineData("index_constituents", "fk_index_constituents_index_identifier", "indexes")]
    [InlineData("index_constituents", "fk_index_constituents_variant_identifier", "item_variants")]
    [InlineData("index_values", "fk_index_values_index_identifier", "indexes")]
    [InlineData("movers_snapshots", "fk_movers_snapshots_game_identifier", "games")]
    [InlineData("movers_snapshots", "fk_movers_snapshots_variant_identifier", "item_variants")]
    public async Task ForeignKeyRestrictsDeletion(string tableName, string constraintName, string referencedTableName)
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
        Assert.Equal("RESTRICT", reader.GetString(1));
    }

    [Fact]
    public async Task MarketCapitalisationSnapshotsHaveNoForeignKeyOnTheScope()
    {
        Assert.Equal(0, await CountAsync(
            new MySqlCommand("SELECT COUNT(*) FROM information_schema.referential_constraints WHERE constraint_schema = DATABASE() AND table_name = 'market_capitalisation_snapshots'")));
    }

    [Theory]
    [InlineData("reference_prices", "listed_value", "decimal(20,4)", "NO")]
    [InlineData("reference_prices", "price", "decimal(18,4)", "YES")]
    [InlineData("reference_prices", "spread_percent", "decimal(9,4)", "YES")]
    [InlineData("reference_prices", "marketplace_count", "tinyint", "NO")]
    [InlineData("reference_prices", "liquidity_score", "tinyint", "YES")]
    [InlineData("reference_prices", "lowest_marketplace_identifier", "smallint", "YES")]
    [InlineData("reference_prices", "calculated_at_utc", "datetime", "NO")]
    [InlineData("reference_price_daily", "listed_value", "decimal(20,4)", "NO")]
    [InlineData("reference_price_hourly", "price", "decimal(18,4)", "YES")]
    [InlineData("marketplaces", "identifier", "smallint", "NO")]
    [InlineData("marketplaces", "connector_name", "varchar(50)", "NO")]
    [InlineData("marketplaces", "website_url", "varchar(255)", "NO")]
    [InlineData("marketplaces", "marketplace_type", "varchar(32)", "NO")]
    [InlineData("marketplaces", "allows_api_redistribution", "tinyint(1)", "NO")]
    [InlineData("marketplaces", "permission_status", "varchar(32)", "NO")]
    [InlineData("marketplace_listing_summaries", "listing_url", "varchar(500)", "YES")]
    [InlineData("marketplace_listing_summaries", "lowest_price", "decimal(18,4)", "YES")]
    [InlineData("marketplace_listing_summaries", "last_seen_at_utc", "datetime", "NO")]
    [InlineData("price_observations", "variant_identifier", "int", "NO")]
    [InlineData("price_observations", "marketplace_identifier", "smallint", "NO")]
    [InlineData("price_observations", "price", "decimal(18,4)", "YES")]
    [InlineData("price_observations", "quantity", "int", "YES")]
    [InlineData("price_rollups_hourly", "observation_count", "smallint", "NO")]
    [InlineData("price_rollups_daily", "bucket_date", "date", "NO")]
    [InlineData("exchange_rates", "units_per_united_states_dollar", "decimal(18,8)", "NO")]
    [InlineData("exchange_rates", "source_name", "varchar(50)", "NO")]
    [InlineData("indexes", "divisor", "decimal(30,10)", "NO")]
    [InlineData("indexes", "base_date", "date", "NO")]
    [InlineData("indexes", "game_identifier", "smallint", "YES")]
    [InlineData("indexes", "current_value_at_utc", "datetime", "YES")]
    [InlineData("indexes", "status", "varchar(32)", "NO")]
    [InlineData("index_constituents", "units", "decimal(24,10)", "NO")]
    [InlineData("index_constituents", "weight", "decimal(12,10)", "NO")]
    [InlineData("index_constituents", "position", "smallint", "NO")]
    [InlineData("index_constituents", "effective_to_date", "date", "YES")]
    [InlineData("index_values", "granularity", "varchar(16)", "NO")]
    [InlineData("index_values", "coverage_percent", "decimal(5,2)", "NO")]
    [InlineData("index_values", "is_final", "tinyint(1)", "NO")]
    [InlineData("movers_snapshots", "identifier", "bigint", "NO")]
    [InlineData("movers_snapshots", "window_key", "varchar(8)", "NO")]
    [InlineData("movers_snapshots", "direction", "varchar(8)", "NO")]
    [InlineData("movers_snapshots", "position", "smallint", "NO")]
    [InlineData("movers_snapshots", "change_percent", "decimal(9,4)", "NO")]
    [InlineData("market_capitalisation_snapshots", "scope_type", "varchar(16)", "NO")]
    [InlineData("market_capitalisation_snapshots", "listed_value", "decimal(22,4)", "NO")]
    [InlineData("market_capitalisation_snapshots", "estimated_capitalisation", "decimal(22,4)", "YES")]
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
    [InlineData("marketplaces", "slug")]
    [InlineData("indexes", "slug")]
    public async Task SlugColumnsUseBinaryCollation(string tableName, string columnName)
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
    public async Task InsertIgnoreOfTheSameObservationTwiceLeavesOneRow()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        const string insert = """
            INSERT IGNORE INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity)
            VALUES (424242, 7, '2027-01-01 11:55:00', 31.2000, 12)
            """;

        await ExecuteAndDisposeAsync(new MySqlCommand(insert, connection, transaction));
        await ExecuteAndDisposeAsync(new MySqlCommand(insert, connection, transaction));

        Assert.Equal(1, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM price_observations WHERE variant_identifier = 424242 AND marketplace_identifier = 7 AND observed_at_utc = '2027-01-01 11:55:00'",
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task IndexValuesAcceptAnHourlyRow()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertProbeIndexAsync(connection, transaction);

        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final)
            SELECT identifier, 'Hourly', '2027-01-01 11:00:00', 1042.37, 100.00, 20, 0 FROM indexes WHERE slug = 'migration-probe-index'
            """,
            connection,
            transaction));

        Assert.Equal(1, await ScalarAndDisposeAsync(new MySqlCommand(
            """
            SELECT COUNT(*) FROM index_values JOIN indexes ON indexes.identifier = index_values.index_identifier
            WHERE indexes.slug = 'migration-probe-index' AND index_values.granularity = 'Hourly'
            """,
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task MoversSnapshotsAcceptTheWindowKeyAndRejectADuplicatePosition()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await InsertProbeVariantAsync(connection, transaction);
        const string insert = """
            INSERT INTO movers_snapshots (created_at_utc, game_identifier, window_key, direction, position, variant_identifier, price, previous_price, change_percent, calculated_at_utc)
            SELECT UTC_TIMESTAMP(), 1, '24-hours', 'Gainers', 1, variants.identifier, 31.65, 31.40, 0.7962, UTC_TIMESTAMP()
            FROM item_variants AS variants JOIN items ON items.identifier = variants.item_identifier
            WHERE items.slug = 'movers-probe-item'
            """;

        await ExecuteAndDisposeAsync(new MySqlCommand(insert, connection, transaction));
        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => ExecuteAndDisposeAsync(new MySqlCommand(insert, connection, transaction)));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_movers_snapshots_game_window_direction_position", exception.Message, StringComparison.Ordinal);
        Assert.Equal(1, await ScalarAndDisposeAsync(new MySqlCommand(
            "SELECT COUNT(*) FROM movers_snapshots WHERE window_key = '24-hours'",
            connection,
            transaction)));
        await transaction.RollbackAsync();
    }

    private static Task InsertProbeIndexAsync(MySqlConnection connection, MySqlTransaction transaction)
    {
        return ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO indexes (created_at_utc, slug, name, configuration_key, game_identifier, base_value, base_date, divisor, status)
            VALUES (UTC_TIMESTAMP(), 'migration-probe-index', 'Migration probe index', 'MigrationProbe', 1, 1000, '2026-12-16', 1, 'Draft')
            """,
            connection,
            transaction));
    }

    private static async Task InsertProbeVariantAsync(MySqlConnection connection, MySqlTransaction transaction)
    {
        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO items (created_at_utc, updated_at_utc, game_identifier, item_class_identifier, source_key, name, slug, status)
            VALUES (UTC_TIMESTAMP(), UTC_TIMESTAMP(), 1, 1, 'movers-probe-item', 'Movers probe item', 'movers-probe-item', 'Active')
            """,
            connection,
            transaction));
        await ExecuteAndDisposeAsync(new MySqlCommand(
            """
            INSERT INTO item_variants (item_identifier, game_identifier, slug, label, sort_order, status, created_at_utc)
            SELECT identifier, 1, 'field-tested', 'Field-Tested', 1, 'Active', UTC_TIMESTAMP() FROM items WHERE slug = 'movers-probe-item'
            """,
            connection,
            transaction));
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

    /// <summary>Runs a count query with a <c>@tableName</c> (and optional <c>@indexName</c>) parameter on a new connection.</summary>
    private async Task<int> CountAsync(MySqlCommand command, string? tableName = null, string? indexName = null)
    {
        await using var connection = await OpenConnectionAsync();
        command.Connection = connection;
        if (tableName is not null)
        {
            command.Parameters.AddWithValue("@tableName", tableName);
        }

        if (indexName is not null)
        {
            command.Parameters.AddWithValue("@indexName", indexName);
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
