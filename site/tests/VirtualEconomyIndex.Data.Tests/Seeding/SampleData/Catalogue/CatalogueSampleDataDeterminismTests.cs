using MySqlConnector;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class CatalogueSampleDataDeterminismTests : IAsyncLifetime
{
    private readonly SeededSampleDatabase first = new();
    private readonly SeededSampleDatabase second = new();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(first.InitializeAsync(), second.InitializeAsync());
    }

    public async Task DisposeAsync()
    {
        await first.DisposeAsync();
        await second.DisposeAsync();
    }

    [Theory]
    [InlineData("items", "identifier")]
    [InlineData("item_variants", "identifier")]
    [InlineData("slugs", "identifier")]
    [InlineData("item_categories", "identifier")]
    [InlineData("container_contents", "container_identifier, item_identifier")]
    public async Task Two_databases_seeded_with_the_same_time_have_identical_rows(string table, string orderBy)
    {
        var firstRows = await DumpAsync(first.Container.ConnectionString, table, orderBy);
        var secondRows = await DumpAsync(second.Container.ConnectionString, table, orderBy);

        Assert.NotEmpty(firstRows);
        Assert.Equal(firstRows, secondRows);
    }

    [Fact]
    public async Task The_items_table_holds_the_forty_items_in_both_databases()
    {
        Assert.Equal(40, (await DumpAsync(first.Container.ConnectionString, "items", "identifier")).Count);
        Assert.Equal(40, (await DumpAsync(second.Container.ConnectionString, "items", "identifier")).Count);
    }

    /// <summary>Every column of every row as text, so the comparison covers all of them (table names come from the attributes above).</summary>
    private static async Task<List<string>> DumpAsync(string connectionString, string table, string orderBy)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The table and column names are constants of this test class.
        command.CommandText = $"SELECT * FROM {table} ORDER BY {orderBy}";
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            var values = new string[reader.FieldCount];
            for (var column = 0; column < reader.FieldCount; column++)
            {
                values[column] = Convert.ToString(reader.GetValue(column), System.Globalization.CultureInfo.InvariantCulture) ?? "NULL";
            }

            rows.Add(string.Join('|', values));
        }

        return rows;
    }
}
