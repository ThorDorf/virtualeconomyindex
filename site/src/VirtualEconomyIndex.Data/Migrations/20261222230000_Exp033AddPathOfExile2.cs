using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// The game Path of Exile 2, not released, with its item class, its own currency (EXP-033, decision URL-3) and release cohort 97, open from the start:
    /// the game itself decides when its pages exist.
    /// </summary>
    public partial class Exp033AddPathOfExile2 : Migration
    {
        private const short GameIdentifier = 34;
        private const short ItemClassIdentifier = 81;
        private const short CurrencyIdentifier = 81;
        private const short CohortNumber = 97;

        private static readonly DateTime CreatedAtUtc = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The game and its currency name each other, so the game is inserted without it first.
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { GameIdentifier, null, CreatedAtUtc, "InGameExchange", false, "Path of Exile 2", null, "PoE 2", "poe2", GameIdentifier, "poe2" });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[] { ItemClassIdentifier, "Item", CreatedAtUtc, GameIdentifier, "Item", "Items", (short)1, "Item" });

            migrationBuilder.InsertData(
                table: "currencies",
                columns: new[] { "identifier", "code", "created_at_utc", "currency_type", "decimal_places", "game_identifier", "is_selectable", "name", "sort_order", "symbol" },
                values: new object[] { CurrencyIdentifier, "POEEXALTED", CreatedAtUtc, "GameCurrency", (byte)2, GameIdentifier, false, "Exalted Orb", CurrencyIdentifier, "exalted" });

            migrationBuilder.UpdateData(
                table: "games",
                keyColumn: "identifier",
                keyValue: GameIdentifier,
                column: "native_currency_identifier",
                value: CurrencyIdentifier);

            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[] { CohortNumber, CohortNumber, CreatedAtUtc, 0, 0m, null, 0, null, 2000, "Open" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(table: "release_cohorts", keyColumn: "identifier", keyValue: CohortNumber);
            migrationBuilder.UpdateData(
                table: "games",
                keyColumn: "identifier",
                keyValue: GameIdentifier,
                column: "native_currency_identifier",
                value: null);
            migrationBuilder.DeleteData(table: "currencies", keyColumn: "identifier", keyValue: CurrencyIdentifier);
            migrationBuilder.DeleteData(table: "item_classes", keyColumn: "identifier", keyValue: ItemClassIdentifier);
            migrationBuilder.DeleteData(table: "games", keyColumn: "identifier", keyValue: GameIdentifier);
        }
    }
}
