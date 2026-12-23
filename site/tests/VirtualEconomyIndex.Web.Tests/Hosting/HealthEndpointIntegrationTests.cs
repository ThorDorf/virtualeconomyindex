using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Data.Composition.Migration;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary><c>GET /health</c> against MySQL 8.4 in a container (decision TECH-8).</summary>
[Trait("Category", "Integration")]
public sealed class HealthEndpointIntegrationTests : IAsyncLifetime
{
    private string databaseConnectionString = string.Empty;

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("health");
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
    }

    [Fact]
    public async Task Health_is_200_after_migrating()
    {
        var connectionString = databaseConnectionString;
        using var factory = new HostingWebApplicationFactory(connectionString);
        using var client = factory.CreateClient();
        await DatabaseMigrator.RunAsync(factory.Services, CancellationToken.None);

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("healthy", document.RootElement.GetProperty("status").GetString());
        var jobs = document.RootElement.GetProperty("jobs");
        Assert.NotEqual(default, jobs.GetProperty("processStartedAtUtc").GetDateTime());
        Assert.Equal(JsonValueKind.Null, jobs.GetProperty("lastCallAtUtc").ValueKind);
        Assert.Equal(JsonValueKind.Null, jobs.GetProperty("runningJob").ValueKind);
    }
}
