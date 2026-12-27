using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>Players spend most of the platinum for arcanes on those at their highest rank, and mean that price when they search for one.</summary>
    public partial class ArcanesOpenAtTheirHighestRank : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql(OpenAt("> 0"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql(OpenAt("= 0"));
        }

        private static string OpenAt(string rank) =>
            "UPDATE items JOIN games ON games.identifier = items.game_identifier JOIN item_categories ON item_categories.identifier = items.category_identifier "
            + "JOIN item_variants ON item_variants.item_identifier = items.identifier SET items.default_variant_identifier = item_variants.identifier "
            + "WHERE games.slug = 'warframe' AND item_categories.name = 'Arcanes' AND CAST(JSON_UNQUOTE(JSON_EXTRACT(item_variants.attributes, '$.rank')) AS SIGNED) " + rank + ";";
    }
}
