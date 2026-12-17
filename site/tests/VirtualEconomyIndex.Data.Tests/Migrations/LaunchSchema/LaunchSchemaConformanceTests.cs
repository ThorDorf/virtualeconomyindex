using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchSchema;

/// <summary>
/// The four launch migrations together against the data model (DAT-014 step 2, data model sections 0 to 3).
/// Every test reads <c>information_schema</c> of the shared, fully migrated MySQL 8.4 container.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed partial class LaunchSchemaConformanceTests(MySqlContainerFixture fixture)
{
    private const string MigrationsHistoryTable = "__EFMigrationsHistory";
    private const int MaximumObjectNameLength = 64;
    private const int MinimumForeignKeyCount = 60;

    private static readonly string[] HighVolumeTableNames =
    [
        "price_observations",
        "price_rollups_hourly",
        "price_rollups_daily",
        "reference_price_hourly",
    ];

    /// <summary>
    /// The data model gives <c>application_log.logged_at_utc</c> the type <c>DATETIME(6)</c> (section 2.6), so log entries
    /// of the same second keep their order; it is the one <c>_utc</c> column that is not <c>DATETIME(0)</c>.
    /// </summary>
    private static readonly HashSet<string> MicrosecondTimeColumns = new(StringComparer.Ordinal) { "application_log.logged_at_utc" };

    [Fact]
    public async Task The_base_tables_are_exactly_the_expected_tables()
    {
        var actual = (await QueryAsync(
                "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE'",
                row => row.GetString(0)))
            .Where(name => name != MigrationsHistoryTable)
            .Order(StringComparer.Ordinal)
            .ToList();
        var expected = ExpectedSchema.PrimaryKeysByTable.Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Equal(76, expected.Count);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task Every_primary_key_matches()
    {
        var actual = (await QueryAsync(
                """
                SELECT table_name, column_name
                FROM information_schema.key_column_usage
                WHERE table_schema = DATABASE() AND constraint_name = 'PRIMARY'
                ORDER BY table_name, ordinal_position
                """,
                row => (Table: row.GetString(0), Column: row.GetString(1))))
            .GroupBy(entry => entry.Table, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(entry => entry.Column).ToArray(), StringComparer.Ordinal);

        foreach (var (table, expectedColumns) in ExpectedSchema.PrimaryKeysByTable)
        {
            Assert.True(actual.TryGetValue(table, out var actualColumns), $"Table {table} has no primary key.");
            Assert.True(expectedColumns.SequenceEqual(actualColumns), $"Table {table}: primary key is ({string.Join(", ", actualColumns)}), expected ({string.Join(", ", expectedColumns)}).");
        }
    }

    [Fact]
    public async Task Every_table_uses_InnoDB_and_the_database_collation()
    {
        var deviations = await QueryAsync(
            """
            SELECT table_name, engine, table_collation
            FROM information_schema.tables
            WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE' AND table_name <> @history
              AND (engine <> 'InnoDB' OR table_collation <> 'utf8mb4_0900_ai_ci')
            """,
            row => $"{row.GetString(0)} ({row.GetString(1)}, {row.GetString(2)})",
            new MySqlParameter("@history", MigrationsHistoryTable));

        Assert.True(deviations.Count == 0, "Tables not InnoDB with utf8mb4_0900_ai_ci: " + string.Join(", ", deviations));
    }

    [Fact]
    public async Task Every_utc_column_is_a_datetime_of_precision_zero()
    {
        var columns = await QueryAsync(
            """
            SELECT table_name, column_name, data_type, COALESCE(datetime_precision, -1)
            FROM information_schema.columns
            WHERE table_schema = DATABASE() AND column_name LIKE '%\_utc' AND table_name <> @history
            """,
            row => (Table: row.GetString(0), Column: row.GetString(1), DataType: row.GetString(2), Precision: row.GetInt32(3)),
            new MySqlParameter("@history", MigrationsHistoryTable));

        Assert.NotEmpty(columns);
        var deviations = columns
            .Where(column => !MicrosecondTimeColumns.Contains($"{column.Table}.{column.Column}"))
            .Where(column => column.DataType != "datetime" || column.Precision != 0)
            .Select(column => $"{column.Table}.{column.Column} ({column.DataType}, precision {column.Precision})")
            .ToList();
        Assert.True(deviations.Count == 0, "Columns that are not DATETIME(0): " + string.Join(", ", deviations));

        foreach (var exception in MicrosecondTimeColumns)
        {
            var column = Assert.Single(columns, candidate => $"{candidate.Table}.{candidate.Column}" == exception);
            Assert.Equal(("datetime", 6), (column.DataType, column.Precision));
        }
    }

    [Fact]
    public async Task Every_price_column_is_decimal_18_4()
    {
        var columns = await QueryAsync(
            """
            SELECT table_name, column_name, column_type
            FROM information_schema.columns
            WHERE table_schema = DATABASE() AND data_type = 'decimal'
              AND (column_name = 'price' OR column_name LIKE '%\_price' OR column_name IN ('expected_value', 'opening_cost'))
            """,
            row => (Table: row.GetString(0), Column: row.GetString(1), ColumnType: row.GetString(2)));

        Assert.NotEmpty(columns);
        var deviations = columns
            .Where(column => column.ColumnType != "decimal(18,4)")
            .Select(column => $"{column.Table}.{column.Column} ({column.ColumnType})")
            .ToList();
        Assert.True(deviations.Count == 0, "Money columns that are not decimal(18,4): " + string.Join(", ", deviations));
    }

    [Fact]
    public async Task No_name_uses_a_forbidden_abbreviation_or_is_longer_than_sixty_four_characters()
    {
        var names = await QueryAsync(
            """
            SELECT 'table' AS kind, table_name AS name FROM information_schema.tables WHERE table_schema = DATABASE()
            UNION SELECT 'column', column_name FROM information_schema.columns WHERE table_schema = DATABASE()
            UNION SELECT 'index', index_name FROM information_schema.statistics WHERE table_schema = DATABASE()
            UNION SELECT 'constraint', constraint_name FROM information_schema.table_constraints WHERE table_schema = DATABASE()
            """,
            row => (Kind: row.GetString(0), Name: row.GetString(1)));

        Assert.NotEmpty(names);
        var abbreviations = names
            .Where(entry => entry.Kind is "table" or "column")
            .Where(entry => ForbiddenAbbreviation().IsMatch(entry.Name))
            .Select(entry => $"{entry.Kind} {entry.Name}")
            .ToList();
        Assert.True(abbreviations.Count == 0, "Names with a forbidden abbreviation (TECH-14): " + string.Join(", ", abbreviations));

        var tooLong = names
            .Where(entry => entry.Name.Length > MaximumObjectNameLength)
            .Select(entry => $"{entry.Kind} {entry.Name}")
            .ToList();
        Assert.True(tooLong.Count == 0, "Names longer than 64 characters: " + string.Join(", ", tooLong));
    }

    [Fact]
    public async Task The_high_volume_price_tables_have_no_partitions_and_no_foreign_keys_and_the_rest_have_enough()
    {
        var partitioned = await QueryAsync(
            """
            SELECT DISTINCT table_name FROM information_schema.partitions
            WHERE table_schema = DATABASE() AND partition_name IS NOT NULL
            """,
            row => row.GetString(0));
        Assert.True(partitioned.Count == 0, "Partitioned tables: " + string.Join(", ", partitioned));

        var foreignKeys = await QueryAsync(
            """
            SELECT table_name, constraint_name
            FROM information_schema.table_constraints
            WHERE table_schema = DATABASE() AND constraint_type = 'FOREIGN KEY'
            ORDER BY table_name, constraint_name
            """,
            row => (Table: row.GetString(0), Name: row.GetString(1)));

        var onHighVolumeTables = foreignKeys.Where(foreignKey => HighVolumeTableNames.Contains(foreignKey.Table)).ToList();
        Assert.True(onHighVolumeTables.Count == 0, "Foreign keys on high-volume tables: " + string.Join(", ", onHighVolumeTables.Select(foreignKey => foreignKey.Name)));

        var elsewhere = foreignKeys.Where(foreignKey => !HighVolumeTableNames.Contains(foreignKey.Table)).ToList();
        Assert.True(
            elsewhere.Count >= MinimumForeignKeyCount,
            $"Expected at least {MinimumForeignKeyCount} foreign keys, found {elsewhere.Count.ToString(CultureInfo.InvariantCulture)}: "
            + string.Join(", ", elsewhere.Select(foreignKey => $"{foreignKey.Table}.{foreignKey.Name}")));
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant or built from table names of the expected list; values travel as parameters.")]
    [Fact]
    public async Task The_index_values_granularity_accepts_hourly_and_daily()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await ExecuteAsync(
            connection,
            transaction,
            """
            INSERT INTO indexes (created_at_utc, slug, name, configuration_key, base_value, base_date, divisor, status)
            VALUES ('2027-01-01 00:00:00', 'dat-014-probe', 'Probe', 'dat-014-probe', 1000, '2027-01-01', 1, 'Active')
            """);
        var indexIdentifier = Convert.ToInt16(
            await new MySqlCommand("SELECT LAST_INSERT_ID()", connection, transaction).ExecuteScalarAsync(),
            CultureInfo.InvariantCulture);
        foreach (var granularity in new[] { "Hourly", "Daily" })
        {
            await ExecuteAsync(
                connection,
                transaction,
                """
                INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final)
                VALUES (@index, @granularity, '2027-01-01 00:00:00', 1000, 100, 1, 1)
                """,
                new MySqlParameter("@index", indexIdentifier),
                new MySqlParameter("@granularity", granularity));
        }

        var count = Convert.ToInt32(
            await new MySqlCommand($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {indexIdentifier.ToString(CultureInfo.InvariantCulture)}", connection, transaction).ExecuteScalarAsync(),
            CultureInfo.InvariantCulture);
        Assert.Equal(2, count);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task Alerts_have_no_notification_channel_column()
    {
        var columns = await QueryAsync(
            "SELECT column_name FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'alerts' AND column_name = 'notification_channel_identifier'",
            row => row.GetString(0));

        Assert.Empty(columns);
    }

    [Fact]
    public async Task Watchlist_items_have_the_primary_key_identifier()
    {
        Assert.Equal(["identifier"], ExpectedSchema.PrimaryKeysByTable["watchlist_items"]);
        var columns = await QueryAsync(
            """
            SELECT column_name FROM information_schema.key_column_usage
            WHERE table_schema = DATABASE() AND table_name = 'watchlist_items' AND constraint_name = 'PRIMARY'
            ORDER BY ordinal_position
            """,
            row => row.GetString(0));

        Assert.Equal(["identifier"], columns);
    }

    [Theory]
    [InlineData("alerts", "ck_alerts_exactly_one_target")]
    [InlineData("watchlist_items", "ck_watchlist_items_exactly_one_target")]
    public async Task The_exactly_one_target_check_constraints_exist(string table, string constraint)
    {
        var found = await QueryAsync(
            """
            SELECT constraint_name FROM information_schema.table_constraints
            WHERE table_schema = DATABASE() AND table_name = @table AND constraint_type = 'CHECK' AND constraint_name = @constraint
            """,
            row => row.GetString(0),
            new MySqlParameter("@table", table),
            new MySqlParameter("@constraint", constraint));

        Assert.Equal([constraint], found);
    }

    [GeneratedRegex("(_id|_qty|_amt|_num|_dt)(_|$)", RegexOptions.CultureInvariant)]
    private static partial Regex ForbiddenAbbreviation();

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant or built from table names of the expected list; values travel as parameters.")]
    private static async Task ExecuteAsync(MySqlConnection connection, MySqlTransaction transaction, string sql, params MySqlParameter[] parameters)
    {
        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant; values travel as parameters.")]
    private async Task<List<TResult>> QueryAsync<TResult>(string sql, Func<MySqlDataReader, TResult> map, params MySqlParameter[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        var results = new List<TResult>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(map(reader));
        }

        return results;
    }
}
