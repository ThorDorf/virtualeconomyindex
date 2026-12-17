using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Fixture;

[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MySqlContainerFixtureTests
{
    private readonly MySqlContainerFixture fixture;

    public MySqlContainerFixtureTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ContainerReportsVersion8Point4()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT VERSION()", connection);

        var version = (string?)await command.ExecuteScalarAsync();

        Assert.StartsWith("8.4", version, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LocalInfileIsOff()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT @@local_infile", connection);

        var value = Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

        Assert.Equal(0, value);
    }

    [Fact]
    public async Task MigrationHistoryTableExists()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = '__EFMigrationsHistory'",
            connection);

        var count = Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task StatementCounterCountsOneStatementForOneSelect()
    {
        await using var context = fixture.CreateContext();
        fixture.StatementCounter.Reset();

        var value = await context.Database.SqlQueryRaw<int>("SELECT 1 AS `Value`").SingleAsync();

        Assert.Equal(1, value);
        Assert.Equal(1, fixture.StatementCounter.Count);
        Assert.Single(fixture.StatementCounter.CommandTexts);
    }
}
