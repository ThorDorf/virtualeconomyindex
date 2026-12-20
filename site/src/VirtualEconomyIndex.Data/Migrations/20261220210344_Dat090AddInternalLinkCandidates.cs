using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class Dat090AddInternalLinkCandidates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "internal_link_candidates",
                columns: table => new
                {
                    job_run_identifier = table.Column<long>(type: "bigint", nullable: false),
                    source_page_identifier = table.Column<int>(type: "int", nullable: false),
                    target_url_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    target_page_identifier = table.Column<int>(type: "int", nullable: true),
                    target_status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    link_count = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_link_candidates", x => new { x.job_run_identifier, x.source_page_identifier, x.target_url_path });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match column gets its collation here
            // (data model section 6; the same pattern as LaunchSiteOperations and Dat088AddSourceHistory).
            migrationBuilder.Sql("ALTER TABLE `internal_link_candidates` MODIFY `target_url_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "internal_link_candidates");
        }
    }
}
