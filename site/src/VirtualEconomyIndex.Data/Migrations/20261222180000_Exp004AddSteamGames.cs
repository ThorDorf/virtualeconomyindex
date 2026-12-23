using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// The games Rust, Dota 2 and Team Fortress 2, not released, each with one item class (EXP-004).
    /// Rows only, changes no table.
    /// </summary>
    public partial class Exp004AddSteamGames : Migration
    {
        private const short RustIdentifier = 30;
        private const short Dota2Identifier = 31;
        private const short TeamFortress2Identifier = 32;
        private const short RustItemClassIdentifier = 130;
        private const short Dota2ItemClassIdentifier = 131;
        private const short TeamFortress2ItemClassIdentifier = 132;

        private static readonly DateTime CreatedAtUtc = new(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "identifier", "attributes", "created_at_utc", "economy_type", "is_released", "name", "native_currency_identifier", "short_name", "slug", "sort_order", "source_game_key" },
                values: new object[,]
                {
                    { RustIdentifier, null, CreatedAtUtc, "SteamCommunityMarket", false, "Rust", null, "Rust", "rust", (short)2, "252490" },
                    { Dota2Identifier, null, CreatedAtUtc, "SteamCommunityMarket", false, "Dota 2", null, "Dota 2", "dota2", (short)3, "570" },
                    { TeamFortress2Identifier, null, CreatedAtUtc, "SteamCommunityMarket", false, "Team Fortress 2", null, "TF2", "tf2", (short)4, "440" },
                });

            migrationBuilder.InsertData(
                table: "item_classes",
                columns: new[] { "identifier", "class_key", "created_at_utc", "game_identifier", "name", "plural_name", "sort_order", "template_name" },
                values: new object[,]
                {
                    { RustItemClassIdentifier, "Skin", CreatedAtUtc, RustIdentifier, "Skin", "Skins", (short)1, "Item" },
                    { Dota2ItemClassIdentifier, "Cosmetic", CreatedAtUtc, Dota2Identifier, "Cosmetic item", "Cosmetic items", (short)1, "Item" },
                    { TeamFortress2ItemClassIdentifier, "Item", CreatedAtUtc, TeamFortress2Identifier, "Item", "Items", (short)1, "Item" },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "item_classes",
                keyColumn: "identifier",
                keyValues: new object[] { RustItemClassIdentifier, Dota2ItemClassIdentifier, TeamFortress2ItemClassIdentifier });
            migrationBuilder.DeleteData(
                table: "games",
                keyColumn: "identifier",
                keyValues: new object[] { RustIdentifier, Dota2Identifier, TeamFortress2Identifier });
        }
    }
}
