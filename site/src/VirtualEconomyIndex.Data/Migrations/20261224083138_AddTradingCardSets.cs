using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>Every card of a set with its price, also the cheap ones without a page of their own.</summary>
    public partial class AddTradingCardSets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.CreateTable(
                name: "trading_card_sets",
                columns: table => new
                {
                    category_identifier = table.Column<int>(type: "int", nullable: false),
                    cards = table.Column<string>(type: "json", nullable: false),
                    released_on = table.Column<DateOnly>(type: "date", nullable: false),
                    every_version_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    version_count = table.Column<int>(type: "int", nullable: false),
                    priced_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trading_card_sets", x => x.category_identifier);
                    table.ForeignKey(
                        name: "FK_trading_card_sets_item_categories_category_identifier",
                        column: x => x.category_identifier,
                        principalTable: "item_categories",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.DropTable(
                name: "trading_card_sets");
        }
    }
}
