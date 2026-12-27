using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>The offers of the game "Trade offer" and the votes of its visitors.</summary>
    public partial class AddTradeOfferItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.CreateTable(
                name: "trade_offer_items",
                columns: table => new
                {
                    round_identifier = table.Column<int>(type: "int", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    is_received = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    slot = table.Column<short>(type: "smallint", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    vote_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_offer_items", x => new { x.round_identifier, x.position, x.is_received, x.slot });
                    table.ForeignKey(
                        name: "FK_trade_offer_items_item_variants_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_trade_offer_items_variant_identifier",
                table: "trade_offer_items",
                column: "variant_identifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.DropTable(
                name: "trade_offer_items");
        }
    }
}
