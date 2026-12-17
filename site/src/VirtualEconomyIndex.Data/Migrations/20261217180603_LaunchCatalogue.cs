using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class LaunchCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER DATABASE CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;");

            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "slugs",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    scope_key = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    entity_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    entity_identifier = table.Column<int>(type: "int", nullable: false),
                    is_current = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_slugs", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "url_redirects",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    from_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    to_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true, collation: "utf8mb4_0900_bin"),
                    status_code = table.Column<short>(type: "smallint", nullable: false),
                    reason = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_url_redirects", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "collection_items",
                columns: table => new
                {
                    collection_identifier = table.Column<int>(type: "int", nullable: false),
                    item_identifier = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_collection_items", x => new { x.collection_identifier, x.item_identifier });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "collections",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    source_key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    image_source_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    released_on = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_collections", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "container_contents",
                columns: table => new
                {
                    container_identifier = table.Column<int>(type: "int", nullable: false),
                    item_identifier = table.Column<int>(type: "int", nullable: false),
                    rarity_identifier = table.Column<short>(type: "smallint", nullable: true),
                    is_special_item = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    drop_probability = table.Column<decimal>(type: "decimal(12,10)", precision: 12, scale: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_container_contents", x => new { x.container_identifier, x.item_identifier });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "container_rarity_odds",
                columns: table => new
                {
                    container_identifier = table.Column<int>(type: "int", nullable: false),
                    rarity_identifier = table.Column<short>(type: "smallint", nullable: false),
                    probability = table.Column<decimal>(type: "decimal(12,10)", precision: 12, scale: 10, nullable: false),
                    source_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_container_rarity_odds", x => new { x.container_identifier, x.rarity_identifier });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "container_valuation_daily",
                columns: table => new
                {
                    container_identifier = table.Column<int>(type: "int", nullable: false),
                    valuation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expected_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    opening_cost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    return_ratio = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false),
                    priced_content_share = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    calculated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_container_valuation_daily", x => new { x.container_identifier, x.valuation_date });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "containers",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    item_identifier = table.Column<int>(type: "int", nullable: false),
                    container_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    key_item_identifier = table.Column<int>(type: "int", nullable: true),
                    attributes = table.Column<string>(type: "json", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_containers", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "currencies",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    code = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    symbol = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false),
                    currency_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    decimal_places = table.Column<sbyte>(type: "tinyint", nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    is_selectable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_currencies", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "games",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    slug = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    short_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_game_key = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true, collation: "utf8mb4_0900_bin"),
                    economy_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    native_currency_identifier = table.Column<short>(type: "smallint", nullable: true),
                    is_released = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    attributes = table.Column<string>(type: "json", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_games", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_games_native_currency_identifier",
                        column: x => x.native_currency_identifier,
                        principalTable: "currencies",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "item_classes",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    class_key = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    plural_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    template_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_classes", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_item_classes_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "rarities",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    rarity_key = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    colour_hex = table.Column<string>(type: "char(7)", fixedLength: true, maxLength: 7, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rarities", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_rarities_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "item_categories",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    parent_category_identifier = table.Column<int>(type: "int", nullable: true),
                    item_class_identifier = table.Column<short>(type: "smallint", nullable: true),
                    path = table.Column<string>(type: "varchar(161)", maxLength: 161, nullable: false, collation: "utf8mb4_0900_bin"),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    item_count = table.Column<int>(type: "int", nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_categories", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_item_categories_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_item_categories_item_class_identifier",
                        column: x => x.item_class_identifier,
                        principalTable: "item_classes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_item_categories_parent_category_identifier",
                        column: x => x.parent_category_identifier,
                        principalTable: "item_categories",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "item_variants",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    item_identifier = table.Column<int>(type: "int", nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    market_hash_name = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true, collation: "utf8mb4_0900_bin"),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    label = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false),
                    estimated_supply = table.Column<long>(type: "bigint", nullable: true),
                    supply_source = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    attributes = table.Column<string>(type: "json", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_variants", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_item_variants_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "items",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    item_class_identifier = table.Column<short>(type: "smallint", nullable: false),
                    category_identifier = table.Column<int>(type: "int", nullable: true),
                    rarity_identifier = table.Column<short>(type: "smallint", nullable: true),
                    source_key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    description = table.Column<string>(type: "text", nullable: true),
                    image_source_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    image_file_name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true),
                    released_on = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    default_variant_identifier = table.Column<int>(type: "int", nullable: true),
                    attributes = table.Column<string>(type: "json", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_items", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_items_category_identifier",
                        column: x => x.category_identifier,
                        principalTable: "item_categories",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_items_default_variant_identifier",
                        column: x => x.default_variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_items_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_items_item_class_identifier",
                        column: x => x.item_class_identifier,
                        principalTable: "item_classes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_items_rarity_identifier",
                        column: x => x.rarity_identifier,
                        principalTable: "rarities",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "marketplace_variant_mappings",
                columns: table => new
                {
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    external_item_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_0900_bin"),
                    variant_identifier = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marketplace_variant_mappings", x => new { x.marketplace_identifier, x.external_item_identifier });
                    table.ForeignKey(
                        name: "fk_marketplace_variant_mappings_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "currencies",
                columns: new[] { "identifier", "code", "created_at_utc", "currency_type", "decimal_places", "game_identifier", "is_selectable", "name", "sort_order", "symbol" },
                values: new object[,]
                {
                    { (short)1, "USD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "US Dollar", (short)1, "$" },
                    { (short)2, "EUR", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Euro", (short)2, "€" },
                    { (short)3, "GBP", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Pound Sterling", (short)3, "£" },
                    { (short)4, "DKK", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Danish Krone", (short)4, "kr" },
                    { (short)5, "PLN", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Zloty", (short)5, "zł" },
                    { (short)6, "BRL", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Brazilian Real", (short)6, "R$" },
                    { (short)7, "TRY", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, true, "Turkish Lira", (short)7, "₺" },
                    { (short)8, "JPY", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)0, null, false, "Yen", (short)8, "¥" },
                    { (short)9, "CZK", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Czech Koruna", (short)9, "Kč" },
                    { (short)10, "HUF", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)0, null, false, "Forint", (short)10, "Ft" },
                    { (short)11, "RON", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Romanian Leu", (short)11, "lei" },
                    { (short)12, "SEK", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Swedish Krona", (short)12, "kr" },
                    { (short)13, "CHF", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Swiss Franc", (short)13, "CHF" },
                    { (short)14, "ISK", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)0, null, false, "Iceland Krona", (short)14, "kr" },
                    { (short)15, "NOK", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Norwegian Krone", (short)15, "kr" },
                    { (short)16, "AUD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Australian Dollar", (short)16, "A$" },
                    { (short)17, "CAD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Canadian Dollar", (short)17, "CA$" },
                    { (short)18, "CNY", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Yuan Renminbi", (short)18, "¥" },
                    { (short)19, "HKD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Hong Kong Dollar", (short)19, "HK$" },
                    { (short)20, "IDR", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)0, null, false, "Rupiah", (short)20, "Rp" },
                    { (short)21, "ILS", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "New Israeli Sheqel", (short)21, "₪" },
                    { (short)22, "INR", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Indian Rupee", (short)22, "₹" },
                    { (short)23, "KRW", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)0, null, false, "Won", (short)23, "₩" },
                    { (short)24, "MXN", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Mexican Peso", (short)24, "MX$" },
                    { (short)25, "MYR", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Malaysian Ringgit", (short)25, "RM" },
                    { (short)26, "NZD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "New Zealand Dollar", (short)26, "NZ$" },
                    { (short)27, "PHP", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Philippine Peso", (short)27, "₱" },
                    { (short)28, "SGD", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Singapore Dollar", (short)28, "S$" },
                    { (short)29, "THB", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Baht", (short)29, "฿" },
                    { (short)30, "ZAR", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Fiat", (sbyte)2, null, false, "Rand", (short)30, "R" }
                });

            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { (short)1, null, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "SteamCommunityMarket", true, "Counter-Strike 2", null, "CS2", "cs2", (short)1, "730" });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[,]
                {
                    { (short)1, "WeaponSkin", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Weapon skin", "Weapon skins", (short)1, "Item" },
                    { (short)2, "Knife", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Knife", "Knives", (short)2, "Item" },
                    { (short)3, "Gloves", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Gloves", "Gloves", (short)3, "Item" },
                    { (short)4, "Sticker", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Sticker", "Stickers", (short)4, "Item" },
                    { (short)5, "Agent", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Agent", "Agents", (short)5, "Item" },
                    { (short)6, "Charm", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Charm", "Charms", (short)6, "Item" },
                    { (short)7, "Container", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Container", "Containers", (short)7, "Container" },
                    { (short)8, "Key", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Key", "Keys", (short)8, "Item" },
                    { (short)9, "Patch", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Patch", "Patches", (short)9, "Item" },
                    { (short)10, "MusicKit", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Music kit", "Music kits", (short)10, "Item" },
                    { (short)11, "Graffiti", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Graffiti", "Graffiti", (short)11, "Item" },
                    { (short)12, "Other", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)1, "Other item", "Other items", (short)12, "Item" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_collection_items_item_identifier",
                table: "collection_items",
                column: "item_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_collections_game_identifier_slug",
                table: "collections",
                columns: new[] { "game_identifier", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_collections_game_identifier_source_key",
                table: "collections",
                columns: new[] { "game_identifier", "source_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_container_contents_item_identifier",
                table: "container_contents",
                column: "item_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_container_contents_rarity_identifier",
                table: "container_contents",
                column: "rarity_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_container_rarity_odds_rarity_identifier",
                table: "container_rarity_odds",
                column: "rarity_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_containers_key_item_identifier",
                table: "containers",
                column: "key_item_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_containers_item_identifier",
                table: "containers",
                column: "item_identifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_currencies_game_identifier",
                table: "currencies",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_currencies_code",
                table: "currencies",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_games_native_currency_identifier",
                table: "games",
                column: "native_currency_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_games_slug",
                table: "games",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_item_categories_item_class_identifier",
                table: "item_categories",
                column: "item_class_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_item_categories_parent_category_identifier",
                table: "item_categories",
                column: "parent_category_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_item_categories_game_identifier_path",
                table: "item_categories",
                columns: new[] { "game_identifier", "path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_item_classes_game_identifier_class_key",
                table: "item_classes",
                columns: new[] { "game_identifier", "class_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_item_variants_game_identifier_market_hash_name",
                table: "item_variants",
                columns: new[] { "game_identifier", "market_hash_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_item_variants_item_identifier_slug",
                table: "item_variants",
                columns: new[] { "item_identifier", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_items_category_identifier",
                table: "items",
                column: "category_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_items_default_variant_identifier",
                table: "items",
                column: "default_variant_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_items_item_class_identifier",
                table: "items",
                column: "item_class_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_items_rarity_identifier",
                table: "items",
                column: "rarity_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_items_game_identifier_slug",
                table: "items",
                columns: new[] { "game_identifier", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_items_game_identifier_source_key",
                table: "items",
                columns: new[] { "game_identifier", "source_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_marketplace_variant_mappings_variant_identifier",
                table: "marketplace_variant_mappings",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_rarities_game_identifier_rarity_key",
                table: "rarities",
                columns: new[] { "game_identifier", "rarity_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_slugs_entity_type_entity_identifier",
                table: "slugs",
                columns: new[] { "entity_type", "entity_identifier" });

            migrationBuilder.CreateIndex(
                name: "uq_slugs_scope_key_slug",
                table: "slugs",
                columns: new[] { "scope_key", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_url_redirects_from_path",
                table: "url_redirects",
                column: "from_path",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_collection_items_collection_identifier",
                table: "collection_items",
                column: "collection_identifier",
                principalTable: "collections",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_collection_items_item_identifier",
                table: "collection_items",
                column: "item_identifier",
                principalTable: "items",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_collections_game_identifier",
                table: "collections",
                column: "game_identifier",
                principalTable: "games",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_contents_container_identifier",
                table: "container_contents",
                column: "container_identifier",
                principalTable: "containers",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_contents_item_identifier",
                table: "container_contents",
                column: "item_identifier",
                principalTable: "items",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_contents_rarity_identifier",
                table: "container_contents",
                column: "rarity_identifier",
                principalTable: "rarities",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_rarity_odds_container_identifier",
                table: "container_rarity_odds",
                column: "container_identifier",
                principalTable: "containers",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_rarity_odds_rarity_identifier",
                table: "container_rarity_odds",
                column: "rarity_identifier",
                principalTable: "rarities",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_container_valuation_daily_container_identifier",
                table: "container_valuation_daily",
                column: "container_identifier",
                principalTable: "containers",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_containers_item_identifier",
                table: "containers",
                column: "item_identifier",
                principalTable: "items",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_containers_key_item_identifier",
                table: "containers",
                column: "key_item_identifier",
                principalTable: "items",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_currencies_game_identifier",
                table: "currencies",
                column: "game_identifier",
                principalTable: "games",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_item_variants_item_identifier",
                table: "item_variants",
                column: "item_identifier",
                principalTable: "items",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            // Oracle's MySql.EntityFrameworkCore provider leaves the column collation out of CREATE TABLE, so the
            // binary collation of the exact-match columns is set here (data model sections 0 and 6).
            migrationBuilder.Sql("ALTER TABLE `games` MODIFY `slug` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `source_game_key` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL;");
            migrationBuilder.Sql("ALTER TABLE `item_categories` MODIFY `path` varchar(161) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `items` MODIFY `source_key` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `item_variants` MODIFY `market_hash_name` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL, MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `marketplace_variant_mappings` MODIFY `external_item_identifier` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `collections` MODIFY `source_key` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `slugs` MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `url_redirects` MODIFY `from_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `to_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_item_variants_item_identifier",
                table: "item_variants");

            migrationBuilder.DropForeignKey(
                name: "fk_currencies_game_identifier",
                table: "currencies");

            migrationBuilder.DropTable(
                name: "collection_items");

            migrationBuilder.DropTable(
                name: "container_contents");

            migrationBuilder.DropTable(
                name: "container_rarity_odds");

            migrationBuilder.DropTable(
                name: "container_valuation_daily");

            migrationBuilder.DropTable(
                name: "marketplace_variant_mappings");

            migrationBuilder.DropTable(
                name: "slugs");

            migrationBuilder.DropTable(
                name: "url_redirects");

            migrationBuilder.DropTable(
                name: "collections");

            migrationBuilder.DropTable(
                name: "containers");

            migrationBuilder.DropTable(
                name: "items");

            migrationBuilder.DropTable(
                name: "item_categories");

            migrationBuilder.DropTable(
                name: "item_variants");

            migrationBuilder.DropTable(
                name: "rarities");

            migrationBuilder.DropTable(
                name: "item_classes");

            migrationBuilder.DropTable(
                name: "games");

            migrationBuilder.DropTable(
                name: "currencies");
        }
    }
}
