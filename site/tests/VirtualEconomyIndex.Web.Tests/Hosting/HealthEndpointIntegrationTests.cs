using System.Net;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Composition.Migration;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary><c>GET /health</c> against MySQL 8.4 in a container (decision TECH-8).</summary>
[Trait("Category", "Integration")]
public sealed class HealthEndpointIntegrationTests : IAsyncLifetime
{
    private const string RootPassword = "health-verification";
    private const string DatabaseName = "virtualeconomyindex_health";

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithUsername("root")
        .WithPassword(RootPassword)
        .Build();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE {DatabaseName} CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci";
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await container.DisposeAsync();
    }

    [Fact]
    public async Task Health_is_200_after_migrating()
    {
        var connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={DatabaseName};User ID=root;Password={RootPassword}";
        using var factory = new HostingWebApplicationFactory(connectionString);
        using var client = factory.CreateClient();
        await DatabaseMigrator.RunAsync(factory.Services, CancellationToken.None);

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("{\"status\":\"healthy\"}", await response.Content.ReadAsStringAsync());
    }
}
