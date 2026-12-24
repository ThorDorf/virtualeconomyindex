using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>The questions of the game "This or that" and the votes of its visitors.</summary>
    public partial class AddThisOrThatPairs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.CreateTable(
                name: "this_or_that_pairs",
                columns: table => new
                {
                    round_identifier = table.Column<int>(type: "int", nullable: false),
                    position = table.Column<short>(type: "smallint", nullable: false),
                    first_variant_identifier = table.Column<int>(type: "int", nullable: false),
                    second_variant_identifier = table.Column<int>(type: "int", nullable: false),
                    first_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    second_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    first_sale_count = table.Column<int>(type: "int", nullable: false),
                    second_sale_count = table.Column<int>(type: "int", nullable: false),
                    sales_until = table.Column<DateOnly>(type: "date", nullable: false),
                    first_vote_count = table.Column<int>(type: "int", nullable: false),
                    second_vote_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_this_or_that_pairs", x => new { x.round_identifier, x.position });
                    table.ForeignKey(
                        name: "FK_this_or_that_pairs_item_variants_first_variant_identifier",
                        column: x => x.first_variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_this_or_that_pairs_item_variants_second_variant_identifier",
                        column: x => x.second_variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_this_or_that_pairs_first_variant_identifier",
                table: "this_or_that_pairs",
                column: "first_variant_identifier");

            migrationBuilder.CreateIndex(
                name: "IX_this_or_that_pairs_second_variant_identifier",
                table: "this_or_that_pairs",
                column: "second_variant_identifier");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.DropTable(
                name: "this_or_that_pairs");
        }
    }
}
