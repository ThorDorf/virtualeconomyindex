using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class LaunchMarketData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "exchange_rates",
                columns: table => new
                {
                    currency_identifier = table.Column<short>(type: "smallint", nullable: false),
                    rate_date = table.Column<DateOnly>(type: "date", nullable: false),
                    units_per_united_states_dollar = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: false),
                    source_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    imported_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exchange_rates", x => new { x.currency_identifier, x.rate_date });
                    table.ForeignKey(
                        name: "fk_exchange_rates_currency_identifier",
                        column: x => x.currency_identifier,
                        principalTable: "currencies",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "indexes",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    configuration_key = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    base_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    base_date = table.Column<DateOnly>(type: "date", nullable: false),
                    divisor = table.Column<decimal>(type: "decimal(30,10)", precision: 30, scale: 10, nullable: false),
                    current_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    previous_close_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    current_value_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indexes", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_indexes_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "market_capitalisation_snapshots",
                columns: table => new
                {
                    scope_type = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    scope_identifier = table.Column<int>(type: "int", nullable: false),
                    snapshot_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    is_daily_close = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    listed_value = table.Column<decimal>(type: "decimal(22,4)", precision: 22, scale: 4, nullable: false),
                    estimated_capitalisation = table.Column<decimal>(type: "decimal(22,4)", precision: 22, scale: 4, nullable: true),
                    variant_count = table.Column<int>(type: "int", nullable: false),
                    priced_variant_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_capitalisation_snapshots", x => new { x.scope_type, x.scope_identifier, x.snapshot_at_utc });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "marketplaces",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    connector_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    website_url = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    marketplace_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    quote_currency_identifier = table.Column<short>(type: "smallint", nullable: false),
                    is_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_displayed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    includes_in_reference_price = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    allows_api_redistribution = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    permission_status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    sort_order = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marketplaces", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_marketplaces_quote_currency_identifier",
                        column: x => x.quote_currency_identifier,
                        principalTable: "currencies",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "movers_snapshots",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    window_key = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false),
                    direction = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    previous_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    change_percent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    calculated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movers_snapshots", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_movers_snapshots_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movers_snapshots_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "price_observations",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    observed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    quantity = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_observations", x => new { x.variant_identifier, x.marketplace_identifier, x.observed_at_utc });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "price_rollups_daily",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    bucket_date = table.Column<DateOnly>(type: "date", nullable: false),
                    open_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    high_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    low_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    close_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    close_quantity = table.Column<int>(type: "int", nullable: true),
                    observation_count = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_rollups_daily", x => new { x.variant_identifier, x.marketplace_identifier, x.bucket_date });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "price_rollups_hourly",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    bucket_start_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    open_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    high_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    low_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    close_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    close_quantity = table.Column<int>(type: "int", nullable: true),
                    observation_count = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_rollups_hourly", x => new { x.variant_identifier, x.marketplace_identifier, x.bucket_start_utc });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "reference_price_daily",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    price_date = table.Column<DateOnly>(type: "date", nullable: false),
                    open_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    high_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    low_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    close_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    marketplace_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    total_quantity = table.Column<int>(type: "int", nullable: false),
                    listed_value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_price_daily", x => new { x.variant_identifier, x.price_date });
                    table.ForeignKey(
                        name: "fk_reference_price_daily_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "reference_price_hourly",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    bucket_start_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    marketplace_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    total_quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_price_hourly", x => new { x.variant_identifier, x.bucket_start_utc });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "index_constituents",
                columns: table => new
                {
                    index_identifier = table.Column<short>(type: "smallint", nullable: false),
                    effective_from_date = table.Column<DateOnly>(type: "date", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    effective_to_date = table.Column<DateOnly>(type: "date", nullable: true),
                    units = table.Column<decimal>(type: "decimal(24,10)", precision: 24, scale: 10, nullable: false),
                    weight = table.Column<decimal>(type: "decimal(12,10)", precision: 12, scale: 10, nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_index_constituents", x => new { x.index_identifier, x.effective_from_date, x.variant_identifier });
                    table.ForeignKey(
                        name: "fk_index_constituents_index_identifier",
                        column: x => x.index_identifier,
                        principalTable: "indexes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_index_constituents_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "index_values",
                columns: table => new
                {
                    index_identifier = table.Column<short>(type: "smallint", nullable: false),
                    granularity = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    period_start_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    open_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    high_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    low_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    coverage_percent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    constituent_count = table.Column<short>(type: "smallint", nullable: false),
                    is_final = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_index_values", x => new { x.index_identifier, x.granularity, x.period_start_utc });
                    table.ForeignKey(
                        name: "fk_index_values_index_identifier",
                        column: x => x.index_identifier,
                        principalTable: "indexes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "marketplace_listing_summaries",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    lowest_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    quantity = table.Column<int>(type: "int", nullable: true),
                    median_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    highest_buy_order_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    sales_count_last_24_hours = table.Column<int>(type: "int", nullable: true),
                    listing_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    last_changed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    last_seen_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_marketplace_listing_summaries", x => new { x.variant_identifier, x.marketplace_identifier });
                    table.ForeignKey(
                        name: "fk_marketplace_listing_summaries_marketplace_identifier",
                        column: x => x.marketplace_identifier,
                        principalTable: "marketplaces",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_marketplace_listing_summaries_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "reference_prices",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    lowest_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    highest_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    lowest_marketplace_identifier = table.Column<short>(type: "smallint", nullable: true),
                    marketplace_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    spread_percent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    total_quantity = table.Column<int>(type: "int", nullable: false),
                    listed_value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: false),
                    change_percent_24_hours = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    change_percent_7_days = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    change_percent_30_days = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    liquidity_score = table.Column<sbyte>(type: "tinyint", nullable: true),
                    price_changed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    calculated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reference_prices", x => x.variant_identifier);
                    table.ForeignKey(
                        name: "fk_reference_prices_lowest_marketplace_identifier",
                        column: x => x.lowest_marketplace_identifier,
                        principalTable: "marketplaces",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reference_prices_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_index_constituents_index_identifier_effective_to_date",
                table: "index_constituents",
                columns: new[] { "index_identifier", "effective_to_date" });

            migrationBuilder.CreateIndex(
                name: "ix_index_constituents_variant_identifier",
                table: "index_constituents",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_indexes_game_identifier",
                table: "indexes",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_indexes_configuration_key",
                table: "indexes",
                column: "configuration_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_indexes_slug",
                table: "indexes",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_marketplace_listing_summaries_last_changed_at_utc",
                table: "marketplace_listing_summaries",
                column: "last_changed_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_marketplace_listing_summaries_marketplace_last_seen",
                table: "marketplace_listing_summaries",
                columns: new[] { "marketplace_identifier", "last_seen_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_marketplaces_quote_currency_identifier",
                table: "marketplaces",
                column: "quote_currency_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_marketplaces_connector_name",
                table: "marketplaces",
                column: "connector_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_marketplaces_slug",
                table: "marketplaces",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_movers_snapshots_variant_identifier",
                table: "movers_snapshots",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_movers_snapshots_game_window_direction_position",
                table: "movers_snapshots",
                columns: new[] { "game_identifier", "window_key", "direction", "position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_price_observations_observed_at_utc",
                table: "price_observations",
                column: "observed_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_price_rollups_daily_bucket_date",
                table: "price_rollups_daily",
                column: "bucket_date");

            migrationBuilder.CreateIndex(
                name: "ix_price_rollups_hourly_bucket_start_utc",
                table: "price_rollups_hourly",
                column: "bucket_start_utc");

            migrationBuilder.CreateIndex(
                name: "ix_reference_price_daily_price_date",
                table: "reference_price_daily",
                column: "price_date");

            migrationBuilder.CreateIndex(
                name: "ix_reference_price_hourly_bucket_start_utc",
                table: "reference_price_hourly",
                column: "bucket_start_utc");

            migrationBuilder.CreateIndex(
                name: "ix_reference_prices_lowest_marketplace_identifier",
                table: "reference_prices",
                column: "lowest_marketplace_identifier");

            migrationBuilder.AddForeignKey(
                name: "fk_marketplace_variant_mappings_marketplace_identifier",
                table: "marketplace_variant_mappings",
                column: "marketplace_identifier",
                principalTable: "marketplaces",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Restrict);

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (data model section 6; the same pattern as LaunchCatalogue).
            migrationBuilder.Sql("ALTER TABLE `marketplaces` MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `indexes` MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_marketplace_variant_mappings_marketplace_identifier",
                table: "marketplace_variant_mappings");

            migrationBuilder.DropTable(
                name: "exchange_rates");

            migrationBuilder.DropTable(
                name: "index_constituents");

            migrationBuilder.DropTable(
                name: "index_values");

            migrationBuilder.DropTable(
                name: "market_capitalisation_snapshots");

            migrationBuilder.DropTable(
                name: "marketplace_listing_summaries");

            migrationBuilder.DropTable(
                name: "movers_snapshots");

            migrationBuilder.DropTable(
                name: "price_observations");

            migrationBuilder.DropTable(
                name: "price_rollups_daily");

            migrationBuilder.DropTable(
                name: "price_rollups_hourly");

            migrationBuilder.DropTable(
                name: "reference_price_daily");

            migrationBuilder.DropTable(
                name: "reference_price_hourly");

            migrationBuilder.DropTable(
                name: "reference_prices");

            migrationBuilder.DropTable(
                name: "indexes");

            migrationBuilder.DropTable(
                name: "marketplaces");
        }
    }
}
