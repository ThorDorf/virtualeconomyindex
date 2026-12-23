using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Tests.ProviderVerification;

namespace VirtualEconomyIndex.Data.Tests.Context;

[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class KeepConnectionOpenInterceptorTests(MySqlContainerFixture fixture)
{
    private readonly FakeTimeProvider clock = new();

    [Fact]
    public async Task All_queries_of_a_context_use_one_connection()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = CreateContext(connectionString);

        var first = await ReadConnectionIdentifierAsync(context);

        Assert.Equal(System.Data.ConnectionState.Open, context.Database.GetDbConnection().State);
        Assert.Equal(first, await ReadConnectionIdentifierAsync(context));
    }

    [Fact]
    public async Task A_connection_the_server_closed_during_a_long_wait_is_opened_again()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = CreateContext(connectionString);
        var first = await ReadConnectionIdentifierAsync(context);
        await using (var server = new MySqlConnection(connectionString))
        {
            await server.OpenAsync();
            await using var kill = new MySqlCommand("KILL @identifier", server);
            kill.Parameters.AddWithValue("@identifier", first);
            await kill.ExecuteNonQueryAsync();
        }

        clock.Advance(TimeSpan.FromSeconds(11));

        Assert.NotEqual(first, await ReadConnectionIdentifierAsync(context));
    }

    [Fact]
    public async Task A_transaction_keeps_its_connection_after_a_long_wait()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = CreateContext(connectionString);
        await ReadConnectionIdentifierAsync(context);
        clock.Advance(TimeSpan.FromSeconds(11));
        await using var transaction = await context.Database.BeginTransactionAsync();
        var first = await ReadConnectionIdentifierAsync(context);
        clock.Advance(TimeSpan.FromSeconds(11));

        Assert.Equal(first, await ReadConnectionIdentifierAsync(context));
        await transaction.CommitAsync();
    }

    private static Task<long> ReadConnectionIdentifierAsync(DbContext context) =>
        context.Database.SqlQueryRaw<long>("SELECT CONNECTION_ID() AS `Value`").SingleAsync();

    private DbContext CreateContext(string connectionString) => new(new DbContextOptionsBuilder()
        .UseMySQL(connectionString)
        .AddInterceptors(new KeepConnectionOpenInterceptor(TimeSpan.FromSeconds(10), clock))
        .Options);
}
