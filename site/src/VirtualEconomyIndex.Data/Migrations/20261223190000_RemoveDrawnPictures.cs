using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>Takes our own drawings off the items: an item has a real picture or none.</summary>
    public partial class RemoveDrawnPictures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql("UPDATE items SET image_source_url = NULL WHERE image_source_url LIKE 'object:%' OR image_source_url LIKE '/images/drawn/%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The drawings no longer exist.
        }
    }
}
