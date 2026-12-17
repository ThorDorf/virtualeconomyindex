using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>
/// Verification (e): one connection string, written with the keys of the production connection string, works for
/// <c>MySql.Data</c> (Entity Framework Core) and for <c>MySqlConnector</c> (raw SQL), as registered by
/// <see cref="DatabaseServiceCollectionExtensions.AddDatabase"/>.
/// </summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectionStringVerificationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task Both_drivers_open_the_same_database_with_one_connection_string()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        await using var services = MigrationServices.Build(connectionString);
        await using var scope = services.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var entityFrameworkConnection = context.Database.GetDbConnection();
        await context.Database.OpenConnectionAsync();
        string? entityFrameworkDatabase;
        try
        {
            await using var command = entityFrameworkConnection.CreateCommand();
            command.CommandText = "SELECT DATABASE()";
            entityFrameworkDatabase = (string?)await command.ExecuteScalarAsync();
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }

        var dataSource = scope.ServiceProvider.GetRequiredService<MySqlDataSource>();
        await using var connectorConnection = await dataSource.OpenConnectionAsync();
        await using var connectorCommand = new MySqlCommand("SELECT DATABASE()", connectorConnection);
        var connectorDatabase = (string?)await connectorCommand.ExecuteScalarAsync();

        Assert.IsType<MySql.Data.MySqlClient.MySqlConnection>(entityFrameworkConnection);
        Assert.Equal(databaseName, entityFrameworkDatabase);
        Assert.Equal(databaseName, connectorDatabase);
    }

    [Fact]
    public async Task Both_drivers_accept_the_production_keys_directly()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var oracleConnection = new MySql.Data.MySqlClient.MySqlConnection(connectionString);
        await oracleConnection.OpenAsync();
        await using var connectorConnection = new MySqlConnection(connectionString);
        await connectorConnection.OpenAsync();

        Assert.Equal(System.Data.ConnectionState.Open, oracleConnection.State);
        Assert.Equal(System.Data.ConnectionState.Open, connectorConnection.State);
        Assert.Equal(oracleConnection.Database, connectorConnection.Database);
    }

    [Fact]
    public async Task The_server_is_mysql_8_4()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        Assert.StartsWith("8.4.", connection.ServerVersion, StringComparison.Ordinal);
    }
}
