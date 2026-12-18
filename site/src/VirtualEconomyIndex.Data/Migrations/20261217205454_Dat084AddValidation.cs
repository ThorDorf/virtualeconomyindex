using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class Dat084AddValidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "validation_event_counts",
                columns: table => new
                {
                    event_date = table.Column<DateOnly>(type: "date", nullable: false),
                    experiment_key = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false, collation: "utf8mb4_0900_bin"),
                    arm_key = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false, collation: "utf8mb4_0900_bin"),
                    event_name = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false, collation: "utf8mb4_0900_bin"),
                    event_count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_validation_event_counts", x => new { x.event_date, x.experiment_key, x.arm_key, x.event_name });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "validation_sign_ups",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    experiment_key = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false, collation: "utf8mb4_0900_bin"),
                    arm_key = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false, collation: "utf8mb4_0900_bin"),
                    normalized_email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    choice_keys = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    page_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    notified_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    delete_after_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_validation_sign_ups", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_validation_sign_ups_delete_after_utc",
                table: "validation_sign_ups",
                column: "delete_after_utc");

            migrationBuilder.CreateIndex(
                name: "uq_validation_sign_ups_experiment_key_normalized_email",
                table: "validation_sign_ups",
                columns: new[] { "experiment_key", "normalized_email" },
                unique: true);

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (the pattern of LaunchCatalogue and LaunchMarketData). The primary key and the unique key are rebuilt by MySQL.
            migrationBuilder.Sql("ALTER TABLE `validation_event_counts` MODIFY `experiment_key` varchar(40) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `arm_key` varchar(40) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `event_name` varchar(40) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `validation_sign_ups` MODIFY `experiment_key` varchar(40) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `arm_key` varchar(40) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "validation_event_counts");

            migrationBuilder.DropTable(
                name: "validation_sign_ups");
        }
    }
}
