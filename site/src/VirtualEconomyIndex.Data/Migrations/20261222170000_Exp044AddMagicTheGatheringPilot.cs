using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// The pilot game Magic: The Gathering, not released, with its item class and release cohort 94 (EXP-044). The identifiers follow
    /// those of Old School RuneScape, whose migration came first.
    /// </summary>
    public partial class Exp044AddMagicTheGatheringPilot : Migration
    {
        private const short GameIdentifier = 21;
        private const short ItemClassIdentifier = 61;
        private const short CohortNumber = 94;

        private static readonly DateTime CreatedAtUtc = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { GameIdentifier, null, CreatedAtUtc, "TradingCards", false, "Magic: The Gathering", null, "Magic", "mtg", GameIdentifier, null });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[] { ItemClassIdentifier, "Card", CreatedAtUtc, GameIdentifier, "Card", "Cards", (short)1, "Item" });

            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[] { CohortNumber, CohortNumber, CreatedAtUtc, 0, 0m, null, 0, null, 500, "Planned" });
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
