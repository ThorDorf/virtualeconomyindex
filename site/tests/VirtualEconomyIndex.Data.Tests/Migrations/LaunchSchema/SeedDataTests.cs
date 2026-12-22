using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchSchema;

/// <summary>The seed rows of the launch migrations (data model section 5) and of the Magic pilot (EXP-044) and the idempotence of migrating again.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SeedDataTests(MySqlContainerFixture fixture)
{
    /// <summary>
    /// The task text says 31, but the explicit list of DAT-010 (and the migration, which is never edited) has 30 codes: the
    /// European Central Bank list no longer carries the Bulgarian lev since 2026-01-01 (see the DAT-010 completion note).
    /// </summary>
    private const int ExpectedCurrencyCount = 30;

    [Fact]
    public async Task The_migrations_seed_the_documented_rows()
    {
        Assert.Equal(2, await CountAsync("games"));
        Assert.Equal(13, await CountAsync("item_classes"));
        Assert.Equal(ExpectedCurrencyCount, await CountAsync("currencies"));
        Assert.Equal(6, await CountAsync("release_cohorts"));
        Assert.Equal(1, await CountAsync("operational_flags"));
    }

    [Fact]
    public async Task Migrating_again_changes_nothing()
    {
        var tables = ExpectedSchema.PrimaryKeysByTable.Keys.Order(StringComparer.Ordinal).ToList();
        var before = await SnapshotAsync(tables);

        int migrationCount;
        await using (var context = fixture.CreateContext())
        {
            Assert.Empty(await context.Database.GetPendingMigrationsAsync());
            await context.Database.MigrateAsync();
            migrationCount = context.Database.GetMigrations().Count();
        }

        var after = await SnapshotAsync(tables);
        Assert.Equal(before, after);
        Assert.Equal(migrationCount, await CountAsync("__EFMigrationsHistory"));
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant or built from table names of the expected list; values travel as parameters.")]
    private async Task<Dictionary<string, string>> SnapshotAsync(IReadOnlyList<string> tables)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        var snapshot = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var table in tables)
        {
            await using var command = new MySqlCommand($"CHECKSUM TABLE `{table}`", connection);
            await using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();
            snapshot[table] = $"{await CountAsync(table)}:{reader.GetValue(1)}";
        }

        return snapshot;
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Every SQL text in this class is a constant or built from table names of the expected list; values travel as parameters.")]
    private async Task<long> CountAsync(string table)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"SELECT COUNT(*) FROM `{table}`", connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
