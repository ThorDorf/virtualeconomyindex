using System.Globalization;
using MySqlConnector;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>Raw reads for the price part tests: the Oracle provider cannot read DATE columns into DateOnly, so tests read through the connector.</summary>
internal static class PricesSampleDatabaseQueries
{
    public static async Task<List<object[]>> RowsAsync(string connectionString, string sql)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Statements are constants of the test classes.
        command.CommandText = sql;
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object[]>();
        while (await reader.ReadAsync())
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            rows.Add(values);
        }

        return rows;
    }

    public static async Task<T> ScalarAsync<T>(string connectionString, string sql)
    {
        var rows = await RowsAsync(connectionString, sql);
        return (T)Convert.ChangeType(rows.Single()[0], typeof(T), CultureInfo.InvariantCulture);
    }

    public static string VariantIdentifierSql(string itemSlug, string variantSlug) =>
        $"(SELECT v.identifier FROM item_variants v JOIN items i ON i.identifier = v.item_identifier WHERE i.slug = '{itemSlug}' AND v.slug = '{variantSlug}')";
}
