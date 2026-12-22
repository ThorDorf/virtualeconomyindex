using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Exp052AddYuGiOhCards;

/// <summary>The three rows of the migration <c>Exp052AddYuGiOhCards</c>.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Exp052AddYuGiOhCardsMigrationTests(MySqlContainerFixture fixture)
{
    [Theory]
    [InlineData(
        "SELECT CONCAT_WS('|', slug, name, short_name, economy_type, IFNULL(source_game_key, 'null'), is_released) FROM games WHERE identifier = 43",
        "yu-gi-oh|Yu-Gi-Oh! Cards|Yu-Gi-Oh!|TradingCards|null|0")]
    [InlineData(
        "SELECT CONCAT_WS('|', identifier, class_key, name, plural_name) FROM item_classes WHERE game_identifier = 43",
        "147|Card|Card|Cards")]
    [InlineData(
        "SELECT CONCAT_WS('|', size_limit, status, page_count) FROM release_cohorts WHERE cohort_number = 99",
        "5000|Planned|0")]
    public async Task TheMigrationAddsTheUnreleasedGameItsClassAndItsCohort(string query, string expected)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // The queries are constants of this class.
        await using var command = new MySqlCommand(query, connection);
#pragma warning restore CA2100

        Assert.Equal(expected, Convert.ToString(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
    }
}
