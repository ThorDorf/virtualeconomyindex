using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>
/// Verification (d): through <c>MySqlConnector</c>, with <c>local_infile</c> off, one parameterised multi-row
/// <c>INSERT ... ON DUPLICATE KEY UPDATE</c> of 1,000 rows updates existing keys and inserts new ones, and a multi-row
/// <c>INSERT IGNORE</c> skips repeated keys (decision TECH-3).
/// </summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class BulkStatementVerificationTests(MySqlContainerFixture fixture)
{
    private const int RowsPerStatement = 1000;

    private const string CreateTable =
        "CREATE TABLE bulk_probes (identifier BIGINT NOT NULL PRIMARY KEY, price DECIMAL(18,4) NOT NULL, quantity INT NOT NULL)";

    [Fact]
    public async Task Local_infile_is_off()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        Assert.Equal(0, await DatabaseQueries.ScalarAsync(connectionString, "SELECT @@GLOBAL.local_infile"));
    }

    [Fact]
    public async Task A_multi_row_upsert_of_1000_rows_updates_existing_keys_and_inserts_new_ones()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var connection = await OpenAsync(connectionString);
        await ExecuteAsync(connection, CreateTable);

        // Keys 1 to 500 exist with price 1.0000 and quantity 1.
        await ExecuteMultiRowAsync(connection, "INSERT INTO bulk_probes (identifier, price, quantity) VALUES ", string.Empty,
            Enumerable.Range(1, 500).Select(key => ((long)key, 1.0000m, 1)).ToList());

        // One statement: keys 1 to 1,000, half of them existing.
        var rows = Enumerable.Range(1, RowsPerStatement).Select(key => ((long)key, 2.5000m + key, key)).ToList();
        var affected = await ExecuteMultiRowAsync(
            connection,
            "INSERT INTO bulk_probes (identifier, price, quantity) VALUES ",
            " AS incoming ON DUPLICATE KEY UPDATE price = incoming.price, quantity = incoming.quantity",
            rows);

        Assert.True(affected > 0);
        Assert.Equal(RowsPerStatement, await DatabaseQueries.ScalarAsync(connectionString, "SELECT COUNT(*) FROM bulk_probes"));
        Assert.Equal(0, await DatabaseQueries.ScalarAsync(connectionString, "SELECT COUNT(*) FROM bulk_probes WHERE price <> 2.5 + identifier OR quantity <> identifier"));
    }

    [Fact]
    public async Task A_multi_row_insert_ignore_skips_repeated_keys()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var connection = await OpenAsync(connectionString);
        await ExecuteAsync(connection, CreateTable);
        await ExecuteMultiRowAsync(connection, "INSERT INTO bulk_probes (identifier, price, quantity) VALUES ", string.Empty,
            Enumerable.Range(1, 250).Select(key => ((long)key, 1.0000m, 1)).ToList());

        // 1,000 rows: keys 1 to 500, each twice. Keys 1 to 250 already exist.
        var rows = Enumerable.Range(0, RowsPerStatement).Select(position => ((long)(position % 500) + 1, 9.0000m, 9)).ToList();
        var affected = await ExecuteMultiRowAsync(connection, "INSERT IGNORE INTO bulk_probes (identifier, price, quantity) VALUES ", string.Empty, rows);

        Assert.Equal(250, affected);
        Assert.Equal(500, await DatabaseQueries.ScalarAsync(connectionString, "SELECT COUNT(*) FROM bulk_probes"));
        Assert.Equal(250, await DatabaseQueries.ScalarAsync(connectionString, "SELECT COUNT(*) FROM bulk_probes WHERE price = 1"));
        Assert.Equal(250, await DatabaseQueries.ScalarAsync(connectionString, "SELECT COUNT(*) FROM bulk_probes WHERE price = 9"));
    }

    private static async Task<MySqlConnection> OpenAsync(string connectionString)
    {
        var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string commandText)
    {
#pragma warning disable CA2100 // Callers pass constant statements.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>One statement, one short transaction: <c>prefix (@p0, @p1, @p2), (...) suffix</c>, three parameters per row.</summary>
    private static async Task<int> ExecuteMultiRowAsync(
        MySqlConnection connection, string prefix, string suffix, IReadOnlyList<(long Identifier, decimal Price, int Quantity)> rows)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        var text = new StringBuilder(prefix);
        for (var position = 0; position < rows.Count; position++)
        {
            if (position > 0)
            {
                text.Append(", ");
            }

            var identifierName = string.Create(CultureInfo.InvariantCulture, $"@identifier{position}");
            var priceName = string.Create(CultureInfo.InvariantCulture, $"@price{position}");
            var quantityName = string.Create(CultureInfo.InvariantCulture, $"@quantity{position}");
            text.Append('(').Append(identifierName).Append(", ").Append(priceName).Append(", ").Append(quantityName).Append(')');
            command.Parameters.AddWithValue(identifierName, rows[position].Identifier);
            command.Parameters.AddWithValue(priceName, rows[position].Price);
            command.Parameters.AddWithValue(quantityName, rows[position].Quantity);
        }

        text.Append(suffix);
#pragma warning disable CA2100 // The statement holds only constant text and parameter names; every value is a parameter.
        command.CommandText = text.ToString();
#pragma warning restore CA2100
        var affected = await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return affected;
    }
}
