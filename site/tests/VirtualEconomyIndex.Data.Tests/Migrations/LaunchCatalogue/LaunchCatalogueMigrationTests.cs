using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchCatalogue;

/// <summary>
/// The migration <c>LaunchCatalogue</c> applied to an empty MySQL 8.4 container (DAT-010 step 4, data model section 6).
/// Tests that write rows do so in a transaction that is rolled back, so the shared container stays as migrated.
/// </summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LaunchCatalogueMigrationTests
{
    private const int MySqlDuplicateEntryError = 1062;
    private const int MySqlRowIsReferencedError = 1451;

    private static readonly string[] TableNames =
    [
        "games",
        "item_classes",
        "item_categories",
        "rarities",
        "items",
        "item_variants",
        "marketplace_variant_mappings",
        "containers",
        "container_contents",
        "container_rarity_odds",
        "container_valuation_daily",
        "collections",
        "collection_items",
        "currencies",
        "slugs",
        "url_redirects",
    ];

    private static readonly DateTime CatalogueSeedCreatedAtUtc = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);

    private readonly MySqlContainerFixture fixture;

    public LaunchCatalogueMigrationTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task AllSixteenTablesExist()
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

        Assert.Equal(16, TableNames.Length);
        Assert.All(TableNames, tableName => Assert.Contains(tableName, existing));
    }

    [Fact]
    public async Task ExactlyOneMigrationNamedLaunchCatalogueIsApplied()
    {
        await using var context = fixture.CreateContext();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();

        Assert.Single(applied, migration => migration.EndsWith("_LaunchCatalogue", StringComparison.Ordinal));
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task DatabaseUsesUtf8mb4WithAccentInsensitiveCollation()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT default_character_set_name, default_collation_name FROM information_schema.schemata WHERE schema_name = DATABASE()",
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal("utf8mb4", reader.GetString(0));
        Assert.Equal("utf8mb4_0900_ai_ci", reader.GetString(1));
    }

    [Fact]
    public async Task MarketHashNameUsesBinaryCollation()
    {
        Assert.Equal("utf8mb4_0900_bin", await ReadColumnCollationAsync("item_variants", "market_hash_name"));
    }

    [Theory]
    [InlineData("games", "slug")]
    [InlineData("games", "source_game_key")]
    [InlineData("item_categories", "path")]
    [InlineData("item_categories", "slug")]
    [InlineData("items", "source_key")]
    [InlineData("items", "slug")]
    [InlineData("item_variants", "slug")]
    [InlineData("marketplace_variant_mappings", "external_item_identifier")]
    [InlineData("collections", "source_key")]
    [InlineData("collections", "slug")]
    [InlineData("slugs", "slug")]
    [InlineData("url_redirects", "from_path")]
    [InlineData("url_redirects", "to_path")]
    public async Task ExactMatchColumnsUseBinaryCollation(string tableName, string columnName)
    {
        Assert.Equal("utf8mb4_0900_bin", await ReadColumnCollationAsync(tableName, columnName));
    }

    [Theory]
    [InlineData("items", "name", "utf8mb4_0900_ai_ci")]
    [InlineData("currencies", "name", "utf8mb4_0900_ai_ci")]
    public async Task OtherTextColumnsUseTheDatabaseCollation(string tableName, string columnName, string collation)
    {
        Assert.Equal(collation, await ReadColumnCollationAsync(tableName, columnName));
    }

    [Theory]
    [InlineData("games", "identifier", "smallint", "NO")]
    [InlineData("games", "attributes", "json", "YES")]
    [InlineData("games", "is_released", "tinyint(1)", "NO")]
    [InlineData("games", "created_at_utc", "datetime", "NO")]
    [InlineData("games", "economy_type", "varchar(32)", "NO")]
    [InlineData("item_categories", "path", "varchar(161)", "NO")]
    [InlineData("rarities", "colour_hex", "char(7)", "NO")]
    [InlineData("items", "identifier", "int", "NO")]
    [InlineData("items", "description", "text", "YES")]
    [InlineData("items", "released_on", "date", "YES")]
    [InlineData("items", "default_variant_identifier", "int", "YES")]
    [InlineData("items", "updated_at_utc", "datetime", "NO")]
    [InlineData("item_variants", "estimated_supply", "bigint", "YES")]
    [InlineData("item_variants", "market_hash_name", "varchar(255)", "YES")]
    [InlineData("container_contents", "drop_probability", "decimal(12,10)", "YES")]
    [InlineData("container_contents", "is_special_item", "tinyint(1)", "NO")]
    [InlineData("container_rarity_odds", "probability", "decimal(12,10)", "NO")]
    [InlineData("container_valuation_daily", "expected_value", "decimal(18,4)", "NO")]
    [InlineData("container_valuation_daily", "return_ratio", "decimal(8,4)", "NO")]
    [InlineData("container_valuation_daily", "priced_content_share", "decimal(5,4)", "NO")]
    [InlineData("currencies", "decimal_places", "tinyint", "NO")]
    [InlineData("currencies", "symbol", "varchar(8)", "NO")]
    [InlineData("url_redirects", "to_path", "varchar(255)", "YES")]
    [InlineData("url_redirects", "status_code", "smallint", "NO")]
    public async Task ColumnsHaveTheDocumentedType(string tableName, string columnName, string columnType, string isNullable)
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

    [Fact]
    public async Task UniqueKeyOnItemsGameIdentifierAndSlugExists()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT non_unique, GROUP_CONCAT(column_name ORDER BY seq_in_index SEPARATOR ',')
            FROM information_schema.statistics
            WHERE table_schema = DATABASE() AND table_name = 'items' AND index_name = 'uq_items_game_identifier_slug'
            GROUP BY non_unique
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        Assert.True(await reader.ReadAsync());
        Assert.Equal(0, Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture));
        Assert.Equal("game_identifier,slug", reader.GetString(1));
    }

    [Theory]
    [InlineData("items", "fk_items_default_variant_identifier", "item_variants")]
    [InlineData("games", "fk_games_native_currency_identifier", "currencies")]
    [InlineData("item_categories", "fk_item_categories_parent_category_identifier", "item_categories")]
    [InlineData("currencies", "fk_currencies_game_identifier", "games")]
    public async Task ForeignKeysRestrictDeletion(string tableName, string constraintName, string referencedTableName)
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
    public async Task MarketplaceVariantMappingsHaveNoForeignKeyOnTheMarketplace()
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            """
            SELECT COUNT(*) FROM information_schema.key_column_usage
            WHERE table_schema = DATABASE() AND table_name = 'marketplace_variant_mappings'
              AND column_name = 'marketplace_identifier' AND referenced_table_name IS NOT NULL
            """,
            connection);

        Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task InsertingTwoItemsWithTheSameGameAndSlugFails()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await InsertItemAsync(connection, transaction, gameIdentifier: 1, sourceKey: "duplicate-slug-first", slug: "duplicate-slug");
        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => InsertItemAsync(connection, transaction, gameIdentifier: 1, sourceKey: "duplicate-slug-second", slug: "duplicate-slug"));

        Assert.Equal(MySqlDuplicateEntryError, exception.Number);
        Assert.Contains("uq_items_game_identifier_slug", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task SlugsThatDifferOnlyInCaseAreDistinct()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await InsertItemAsync(connection, transaction, gameIdentifier: 1, sourceKey: "case-lower", slug: "case-slug");
        await InsertItemAsync(connection, transaction, gameIdentifier: 1, sourceKey: "case-upper", slug: "Case-Slug");

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task SeedRowsArePresent()
    {
        await using var context = fixture.CreateContext();

        var games = await context.Set<Game>().AsNoTracking().ToListAsync();
        var itemClasses = await context.Set<ItemClass>().AsNoTracking().OrderBy(itemClass => itemClass.Identifier).ToListAsync();
        var currencies = await context.Set<Currency>().AsNoTracking().OrderBy(currency => currency.Identifier).ToListAsync();

        var game = Assert.Single(games);
        Assert.Equal(1, game.Identifier);
        Assert.Equal("cs2", game.Slug);
        Assert.Equal("Counter-Strike 2", game.Name);
        Assert.Equal("CS2", game.ShortName);
        Assert.Equal("730", game.SourceGameKey);
        Assert.Equal(EconomyType.SteamCommunityMarket, game.EconomyType);
        Assert.True(game.IsReleased);
        Assert.Null(game.NativeCurrencyIdentifier);

        Assert.Equal(12, itemClasses.Count);
        Assert.Equal(
            ["WeaponSkin", "Knife", "Gloves", "Sticker", "Agent", "Charm", "Container", "Key", "Patch", "MusicKit", "Graffiti", "Other"],
            itemClasses.Select(itemClass => itemClass.ClassKey));
        Assert.All(itemClasses, itemClass => Assert.Equal(itemClass.Identifier, itemClass.SortOrder));
        Assert.Equal("Container", Assert.Single(itemClasses, itemClass => itemClass.TemplateName == ItemClassTemplate.Container).ClassKey);

        Assert.Equal(30, currencies.Count);
        Assert.Equal(
            ["USD", "EUR", "GBP", "DKK", "PLN", "BRL", "TRY"],
            currencies.Where(currency => currency.IsSelectable).Select(currency => currency.Code));
        Assert.All(currencies, currency => Assert.Equal(CurrencyType.Fiat, currency.CurrencyType));
        Assert.Equal(
            ["HUF", "IDR", "ISK", "JPY", "KRW"],
            currencies.Where(currency => currency.DecimalPlaces == 0).Select(currency => currency.Code).Order(StringComparer.Ordinal));
        Assert.All(currencies, currency => Assert.Equal(CatalogueSeedCreatedAtUtc, currency.CreatedAtUtc));
    }

    [Fact]
    public async Task DeletingAGameThatHasItemsFails()
    {
        await using var connection = await OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await ExecuteAndDisposeAsync(new MySqlCommand("INSERT INTO games (identifier, created_at_utc, slug, name, short_name, economy_type, is_released, sort_order) VALUES (900, UTC_TIMESTAMP(), 'restrict-probe', 'Restrict probe', 'Probe', 'TradingCards', 0, 900)", connection, transaction));
        await ExecuteAndDisposeAsync(new MySqlCommand("INSERT INTO items (created_at_utc, updated_at_utc, game_identifier, item_class_identifier, source_key, name, slug, status) VALUES (UTC_TIMESTAMP(), UTC_TIMESTAMP(), 900, 1, 'restrict-probe-item', 'Restrict probe item', 'restrict-probe-item', 'Active')", connection, transaction));

        var exception = await Assert.ThrowsAsync<MySqlException>(
            () => ExecuteAndDisposeAsync(new MySqlCommand("DELETE FROM games WHERE identifier = 900", connection, transaction)));

        Assert.Equal(MySqlRowIsReferencedError, exception.Number);
        Assert.Contains("fk_items_game_identifier", exception.Message, StringComparison.Ordinal);
        await transaction.RollbackAsync();
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        return connection;
    }

    private async Task<string?> ReadColumnCollationAsync(string tableName, string columnName)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = new MySqlCommand(
            "SELECT collation_name FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = @tableName AND column_name = @columnName",
            connection);
        command.Parameters.AddWithValue("@tableName", tableName);
        command.Parameters.AddWithValue("@columnName", columnName);
        return (string?)await command.ExecuteScalarAsync();
    }

    private static Task InsertItemAsync(MySqlConnection connection, MySqlTransaction transaction, short gameIdentifier, string sourceKey, string slug)
    {
        var command = new MySqlCommand(
            """
            INSERT INTO items (created_at_utc, updated_at_utc, game_identifier, item_class_identifier, source_key, name, slug, status)
            VALUES (UTC_TIMESTAMP(), UTC_TIMESTAMP(), @gameIdentifier, 1, @sourceKey, @sourceKey, @slug, 'Active')
            """,
            connection,
            transaction);
        command.Parameters.AddWithValue("@gameIdentifier", gameIdentifier);
        command.Parameters.AddWithValue("@sourceKey", sourceKey);
        command.Parameters.AddWithValue("@slug", slug);
        return ExecuteAndDisposeAsync(command);
    }

    private static async Task ExecuteAndDisposeAsync(MySqlCommand command)
    {
        await using (command)
        {
            await command.ExecuteNonQueryAsync();
        }
    }
}
