using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// Makes room in the release cohorts of RuneScape 3 (95), Final Fantasy XIV (100) and EVE Online (101). They were filled to their
    /// 5,000 pages before the items had a rank, in the order they were imported, and shut out PLEX and the partyhats. Whoever enters
    /// now enters by rank.
    /// </summary>
    public partial class WidenFullGameCohorts : Migration
    {
        private const int SizeBefore = 5000;
        private const int Size = 10000;

        private static readonly short[] CohortNumbers = [95, 100, 101];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => SetSize(migrationBuilder, Size);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => SetSize(migrationBuilder, SizeBefore);

        private static void SetSize(MigrationBuilder migrationBuilder, int size)
        {
            foreach (var cohortNumber in CohortNumbers)
            {
                migrationBuilder.UpdateData(table: "release_cohorts", keyColumn: "identifier", keyValue: cohortNumber, column: "size_limit", value: size);
            }
        }
    }
}
