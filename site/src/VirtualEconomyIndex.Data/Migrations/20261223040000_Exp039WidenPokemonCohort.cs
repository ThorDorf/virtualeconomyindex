using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// Makes room in the release cohort of Pokémon (96) for its sealed products and for more cards of each set: about 6,200 pages (EXP-039).
    /// </summary>
    public partial class Exp039WidenPokemonCohort : Migration
    {
        private const short CohortNumber = 96;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.UpdateData(table: "release_cohorts", keyColumn: "identifier", keyValue: CohortNumber, column: "size_limit", value: 10000);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.UpdateData(table: "release_cohorts", keyColumn: "identifier", keyValue: CohortNumber, column: "size_limit", value: 5000);
    }
}
