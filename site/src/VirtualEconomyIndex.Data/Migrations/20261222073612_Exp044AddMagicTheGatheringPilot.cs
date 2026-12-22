using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class Exp044AddMagicTheGatheringPilot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { (short)2, null, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "TradingCards", false, "Magic: The Gathering", null, "Magic", "mtg", (short)2, null });

            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[] { (short)90, (short)90, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 500, "Planned" });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[] { (short)13, "Card", new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), (short)2, "Card", "Cards", (short)13, "Item" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "item_classes",
                keyColumn: "identifier",
                keyValue: (short)13);

            migrationBuilder.DeleteData(
                table: "release_cohorts",
                keyColumn: "identifier",
                keyValue: (short)90);

            migrationBuilder.DeleteData(
                table: "games",
                keyColumn: "identifier",
                keyValue: (short)2);
        }
    }
}
