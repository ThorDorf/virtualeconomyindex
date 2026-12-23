using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Exp004AddSteamGames;

/// <summary>The rows of the migration <c>Exp004AddSteamGames</c>.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Exp004AddSteamGamesMigrationTests(MySqlContainerFixture fixture)
{
    [Theory]
    [InlineData(
        "SELECT GROUP_CONCAT(CONCAT_WS('|', slug, name, short_name, economy_type, source_game_key, is_released) ORDER BY identifier) FROM games WHERE identifier BETWEEN 30 AND 32",
        "rust|Rust|Rust|SteamCommunityMarket|252490|0,dota2|Dota 2|Dota 2|SteamCommunityMarket|570|0,tf2|Team Fortress 2|TF2|SteamCommunityMarket|440|0")]
    [InlineData(
        "SELECT GROUP_CONCAT(CONCAT_WS('|', game_identifier, class_key, plural_name, template_name) ORDER BY identifier) FROM item_classes WHERE identifier BETWEEN 130 AND 132",
        "30|Skin|Skins|Item,31|Cosmetic|Cosmetic items|Item,32|Item|Items|Item")]
    public async Task TheMigrationAddsTheUnreleasedGamesAndTheirClasses(string query, string expected)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // The queries are constants of this class.
        await using var command = new MySqlCommand(query, connection);
#pragma warning restore CA2100

        Assert.Equal(expected, Convert.ToString(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
    }
}
