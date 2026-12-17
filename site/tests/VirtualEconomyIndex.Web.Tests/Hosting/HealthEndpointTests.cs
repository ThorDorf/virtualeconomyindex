using System.Net;
using System.Text.Json;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary><c>GET /health</c> without a database (architecture section 3.8).</summary>
public sealed class HealthEndpointTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task Health_is_503_when_the_database_port_is_closed()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("unhealthy", document.RootElement.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("reason").GetString()));
    }

    [Fact]
    public async Task Health_answers_within_the_time_limit_when_the_database_is_unreachable()
    {
        using var client = factory.CreateClient();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(10), $"Health took {stopwatch.Elapsed}.");
    }
}
