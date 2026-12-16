using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>First of two migrations that exist only in this test assembly; see <see cref="MigrationServices"/>.</summary>
[DbContext(typeof(VirtualEconomyIndexDbContext))]
[Migration("20261216000001_ProbeCreateTable")]
public sealed class ProbeMigrationCreateTable : Microsoft.EntityFrameworkCore.Migrations.Migration
{
    public const string TableName = "migration_probes";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: TableName,
            columns: table => new
            {
                identifier = table.Column<long>(type: "bigint", nullable: false),
                note = table.Column<string>(type: "varchar(64)", nullable: false),
            },
            constraints: table => table.PrimaryKey("PRIMARY", row => row.identifier));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: TableName);
    }
}
