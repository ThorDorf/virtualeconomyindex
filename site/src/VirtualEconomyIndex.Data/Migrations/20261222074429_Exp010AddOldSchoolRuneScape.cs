using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// The game Old School RuneScape, not released, with its item class and its own currency (EXP-010, decision URL-3), and room for
    /// the code of a game currency in <c>source_price_daily</c>, as in <c>currencies.code</c>. The identifiers leave the numbers
    /// below them to the games that are added at the same time.
    /// </summary>
    public partial class Exp010AddOldSchoolRuneScape : Migration
    {
        private const short GameIdentifier = 20;
        private const short ItemClassIdentifier = 60;
        private const short CurrencyIdentifier = 60;

        private static readonly DateTime CreatedAtUtc = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "currency_code",
                table: "source_price_daily",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(3)",
                oldFixedLength: true,
                oldMaxLength: 3);

            // The game and its currency name each other, so the game is inserted without it first.
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[] { GameIdentifier, null, CreatedAtUtc, "InGameExchange", false, "Old School RuneScape", null, "OSRS", "osrs", GameIdentifier, "osrs" });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[] { ItemClassIdentifier, "Item", CreatedAtUtc, GameIdentifier, "Item", "Items", (short)1, "Item" });

            migrationBuilder.InsertData(
                table: "currencies",
                columns: new[] { "identifier", "code", "created_at_utc", "currency_type", "decimal_places", "game_identifier", "is_selectable", "name", "sort_order", "symbol" },
                values: new object[] { CurrencyIdentifier, "OSRSCOINS", CreatedAtUtc, "GameCurrency", (byte)0, GameIdentifier, false, "Old School RuneScape gold", CurrencyIdentifier, "gp" });

            migrationBuilder.UpdateData(
                table: "games",
                keyColumn: "identifier",
                keyValue: GameIdentifier,
                column: "native_currency_identifier",
                value: CurrencyIdentifier);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "games",
                keyColumn: "identifier",
                keyValue: GameIdentifier,
                column: "native_currency_identifier",
                value: null);
            migrationBuilder.DeleteData(table: "currencies", keyColumn: "identifier", keyValue: CurrencyIdentifier);
            migrationBuilder.DeleteData(table: "item_classes", keyColumn: "identifier", keyValue: ItemClassIdentifier);
            migrationBuilder.DeleteData(table: "games", keyColumn: "identifier", keyValue: GameIdentifier);

            migrationBuilder.AlterColumn<string>(
                name: "currency_code",
                table: "source_price_daily",
                type: "char(3)",
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(10)",
                oldMaxLength: 10);
        }
    }
}
