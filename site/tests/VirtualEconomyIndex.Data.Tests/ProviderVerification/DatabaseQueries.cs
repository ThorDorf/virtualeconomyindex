using MySqlConnector;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Small parameterised reads of <c>information_schema</c> and of probe tables, through <c>MySqlConnector</c>.</summary>
public static class DatabaseQueries
{
    public static async Task<long> CountTablesAsync(string connectionString, string tableName)
    {
        return await ScalarAsync(
            connectionString,
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = @tableName",
            ("@tableName", tableName));
    }

    public static async Task<long> CountColumnsAsync(string connectionString, string tableName, string columnName)
    {
        return await ScalarAsync(
            connectionString,
            "SELECT COUNT(*) FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            ("@tableName", tableName),
            ("@columnName", columnName));
    }

    public static async Task<long> CountMigrationHistoryRowsAsync(string connectionString)
    {
        return await ScalarAsync(connectionString, "SELECT COUNT(*) FROM `__EFMigrationsHistory`");
    }

    public static async Task<long> ScalarAsync(string connectionString, string commandText, params (string Name, object Value)[] parameters)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Callers pass constant statements; values travel as parameters.
        command.CommandText = commandText;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Columns of one table from <c>information_schema.columns</c>, keyed by column name, with
    /// <c>column_type</c> and <c>character_set_name</c>.
    /// </summary>
    public static async Task<Dictionary<string, (string ColumnType, string? CharacterSet)>> ReadColumnsAsync(string connectionString, string tableName)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT column_name, column_type, character_set_name FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName";
        command.Parameters.AddWithValue("@tableName", tableName);

        var columns = new Dictionary<string, (string ColumnType, string? CharacterSet)>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns[reader.GetString(0)] = (reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2));
        }

        return columns;
    }
}
