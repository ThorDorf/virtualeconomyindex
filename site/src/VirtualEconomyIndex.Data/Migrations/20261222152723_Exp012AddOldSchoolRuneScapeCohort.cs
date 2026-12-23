using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>The release cohort of the item pages of Old School RuneScape (EXP-012, SEO-2). Adds one row, changes no table.</summary>
    public partial class Exp012AddOldSchoolRuneScapeCohort : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[] { (short)90, (short)90, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 5000, "Open" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "release_cohorts",
                keyColumn: "identifier",
                keyValue: (short)90);
        }
    }
}
