using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Exp044AddMagicTheGatheringPilot;

/// <summary>The three rows of the migration <c>Exp044AddMagicTheGatheringPilot</c>, and that cohorts 1 to 5 are as they were.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Exp044AddMagicTheGatheringPilotMigrationTests(MySqlContainerFixture fixture)
{
    [Theory]
    [InlineData(
        "SELECT CONCAT_WS('|', slug, name, short_name, economy_type, IFNULL(source_game_key, 'null'), is_released, sort_order) FROM games WHERE identifier = 21",
        "mtg|Magic: The Gathering|Magic|TradingCards|null|0|21")]
    [InlineData(
        "SELECT CONCAT_WS('|', class_key, name, plural_name, template_name) FROM item_classes WHERE game_identifier = 21",
        "Card|Card|Cards|Item")]
    [InlineData(
        "SELECT CONCAT_WS('|', size_limit, status, page_count, indexed_page_count, IFNULL(opened_at_utc, 'null')) FROM release_cohorts WHERE cohort_number = 90",
        "500|Planned|0|0|null")]
    [InlineData(
        "SELECT GROUP_CONCAT(cohort_number, ':', size_limit, ':', status ORDER BY cohort_number) FROM release_cohorts WHERE cohort_number <> 90",
        "1:300:Planned,2:1500:Planned,3:5000:Planned,4:10000:Planned,5:20000:Planned")]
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
