using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Second of two migrations that exist only in this test assembly.</summary>
[DbContext(typeof(VirtualEconomyIndexDbContext))]
[Migration("20261216000002_ProbeAddColumn")]
public sealed class ProbeMigrationAddColumn : Microsoft.EntityFrameworkCore.Migrations.Migration
{
    public const string ColumnName = "observed_at_utc";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: ColumnName,
            table: ProbeMigrationCreateTable.TableName,
            type: "datetime(0)",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: ColumnName, table: ProbeMigrationCreateTable.TableName);
    }
}
