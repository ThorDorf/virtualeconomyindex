using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Tests.ProviderVerification;

namespace VirtualEconomyIndex.Data.Tests.Context;

[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class QueryTimeLimitInterceptorTests(MySqlContainerFixture fixture)
{
    private const string Endless = "SELECT COUNT(*) AS `Value` FROM information_schema.columns AS a, information_schema.columns AS b, information_schema.columns AS c";

    [Theory]
    [InlineData("SELECT 1", "SELECT /*+ MAX_EXECUTION_TIME(2000) */ 1")]
    [InlineData("SELECT /*+ NO_MERGE(a) */ 1", "SELECT /*+ MAX_EXECUTION_TIME(2000) NO_MERGE(a) */ 1")]
    [InlineData("INSERT INTO a SELECT 1", "INSERT INTO a SELECT 1")]
    public void Only_a_reading_statement_gets_the_limit(string statement, string expected) =>
        Assert.Equal(expected, new QueryTimeLimitInterceptor(2).AddLimit(statement));

    [Fact]
    public async Task The_server_ends_a_query_that_takes_too_long_and_the_connection_works_on()
    {
        await using var context = CreateContext(await fixture.CreateDatabaseAsync());

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => context.Database.SqlQueryRaw<long>(Endless).ToListAsync());

        Assert.Contains("maximum statement execution time exceeded", exception.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal([1L], await context.Database.SqlQueryRaw<long>("SELECT 1 AS `Value`").ToListAsync());
    }

    [Fact]
    public async Task A_cancelled_query_does_not_go_on_in_the_server()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = CreateContext(connectionString);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<Exception>(() => context.Database.SqlQueryRaw<long>(Endless).ToListAsync(cancellation.Token));
        await Task.Delay(TimeSpan.FromSeconds(3));

        await using var server = new MySqlConnection(connectionString);
        await server.OpenAsync();
        await using var running = new MySqlCommand(
            "SELECT COUNT(*) FROM information_schema.processlist WHERE db = DATABASE() AND command <> 'Sleep' AND id <> CONNECTION_ID()", server);
        Assert.Equal(0L, Convert.ToInt64(await running.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
    }

    private static DbContext CreateContext(string connectionString) => new(new DbContextOptionsBuilder()
        .UseMySQL(connectionString)
        .AddInterceptors(new QueryTimeLimitInterceptor(2))
        .Options);
}
