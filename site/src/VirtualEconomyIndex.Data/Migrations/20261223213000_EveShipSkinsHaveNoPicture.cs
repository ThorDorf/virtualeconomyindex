using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>The picture service of EVE Online has no picture of a ship SKIN, so its address showed a broken picture.</summary>
    public partial class EveShipSkinsHaveNoPicture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql("UPDATE items JOIN games ON games.identifier = items.game_identifier JOIN item_categories ON item_categories.identifier = items.category_identifier SET items.image_source_url = NULL WHERE games.slug = 'eve' AND item_categories.name = 'Ship SKINs';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The addresses led nowhere.
        }
    }
}
