using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// The game Yu-Gi-Oh! cards, not released, with its item class and its open release cohort 99 (EXP-052, PROD-5). GameReleaseJob shows it once its
    /// prices are there.
    /// </summary>
    public partial class Exp052AddYuGiOhCards : Migration
    {
        private const short GameIdentifier = 43;
        private const short ItemClassIdentifier = 147;
        private const short CohortNumber = 99;

        private static readonly DateTime CreatedAtUtc = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { GameIdentifier, null, CreatedAtUtc, "TradingCards", false, "Yu-Gi-Oh! Cards", null, "Yu-Gi-Oh!", "yu-gi-oh", GameIdentifier, null });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[] { ItemClassIdentifier, "Card", CreatedAtUtc, GameIdentifier, "Card", "Cards", (short)1, "Item" });

            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[] { CohortNumber, CohortNumber, CreatedAtUtc, 0, 0m, null, 0, null, 5000, "Open" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(table: "release_cohorts", keyColumn: "identifier", keyValue: CohortNumber);
            migrationBuilder.DeleteData(table: "item_classes", keyColumn: "identifier", keyValue: ItemClassIdentifier);
            migrationBuilder.DeleteData(table: "games", keyColumn: "identifier", keyValue: GameIdentifier);
        }
    }
}
