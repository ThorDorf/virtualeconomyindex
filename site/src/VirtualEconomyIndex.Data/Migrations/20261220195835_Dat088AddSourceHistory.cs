using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class Dat088AddSourceHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "history_basis",
                table: "reference_price_daily",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Archive");

            migrationBuilder.CreateTable(
                name: "source_price_daily",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    source_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, collation: "utf8mb4_0900_bin"),
                    price_date = table.Column<DateOnly>(type: "date", nullable: false),
                    price_kind = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    price_amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false),
                    volume = table.Column<int>(type: "int", nullable: true),
                    imported_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_source_price_daily", x => new { x.variant_identifier, x.source_name, x.price_date, x.price_kind });
                    table.ForeignKey(
                        name: "fk_source_price_daily_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "source_sales_statistics",
                columns: table => new
                {
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    source_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false, collation: "utf8mb4_0900_bin"),
                    window_days = table.Column<short>(type: "smallint", nullable: false),
                    minimum_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    maximum_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    average_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    median_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    volume = table.Column<int>(type: "int", nullable: false),
                    currency_code = table.Column<string>(type: "char(3)", fixedLength: true, maxLength: 3, nullable: false),
                    observed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_source_sales_statistics", x => new { x.variant_identifier, x.source_name, x.window_days });
                    table.ForeignKey(
                        name: "fk_source_sales_statistics_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_source_price_daily_source_name_price_date",
                table: "source_price_daily",
                columns: new[] { "source_name", "price_date" });

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (the pattern of LaunchCatalogue and LaunchMarketData). Keys that use the columns are rebuilt by MySQL.
            migrationBuilder.Sql("ALTER TABLE `source_price_daily` MODIFY `source_name` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `source_sales_statistics` MODIFY `source_name` varchar(50) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "source_price_daily");

            migrationBuilder.DropTable(
                name: "source_sales_statistics");

            migrationBuilder.DropColumn(
                name: "history_basis",
                table: "reference_price_daily");
        }
    }
}
