using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.LaunchSchema;

/// <summary>
/// The launch migrations on a second, fresh MySQL 8.4 container, one at a time, then down to the empty database and up
/// again (DAT-014 step 4; data model section 6: every migration applies to an empty container).
/// </summary>
[Trait("Category", "Integration")]
public sealed class EmptyDatabaseMigrationTests : IAsyncLifetime
{
    private const string EmptyDatabaseTarget = "0";
    private const string MigrationsHistoryTable = "__EFMigrationsHistory";

    private string databaseConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("empty_database_migration_tests");
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
    }

    [Fact]
    public async Task The_migrations_apply_one_at_a_time_and_down_to_zero_and_up_again()
    {
        await using var context = CreateContext();
        var migrationNames = context.GetService<IMigrationsAssembly>().Migrations.Keys.Order(StringComparer.Ordinal).ToList();
        Assert.Equal(["LaunchCatalogue", "LaunchMarketData", "LaunchSiteOperations", "LaunchAccounts"], migrationNames.Select(name => name[(name.IndexOf('_', StringComparison.Ordinal) + 1)..]).Take(4));
        Assert.Equal(0, await CountTablesAsync());

        var migrator = context.GetService<IMigrator>();
        var previousTableCount = 0;
        foreach (var name in migrationNames)
        {
            await migrator.MigrateAsync(name);
            var tableCount = await CountTablesAsync();
            // A migration that adds a game (Exp010) adds rows and no table.
            Assert.True(tableCount >= previousTableCount, $"Migration {name} removed a table.");
            previousTableCount = tableCount;
        }

        Assert.Equal(ExpectedSchema.PrimaryKeysByTable.Count, previousTableCount);
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());

        await migrator.MigrateAsync(EmptyDatabaseTarget);
        Assert.Equal(0, await CountTablesAsync());
        Assert.Equal(migrationNames.Count, (await context.Database.GetPendingMigrationsAsync()).Count());

        await migrator.MigrateAsync();
        Assert.Equal(ExpectedSchema.PrimaryKeysByTable.Count, await CountTablesAsync());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    private VirtualEconomyIndexDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<VirtualEconomyIndexDbContext>()
            .UseMySQL(databaseConnectionString)
            .Options;
        return new VirtualEconomyIndexDbContext(options);
    }

    /// <summary>The number of base tables without the migrations history table.</summary>
    private async Task<int> CountTablesAsync()
    {
        await using var connection = new MySqlConnection(databaseConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE' AND table_name <> @history",
            connection);
        command.Parameters.AddWithValue("@history", MigrationsHistoryTable);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
