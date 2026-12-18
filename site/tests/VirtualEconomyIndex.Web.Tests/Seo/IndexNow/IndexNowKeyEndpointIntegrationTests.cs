using System.Net;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexNow;

/// <summary>The one Web host serves the IndexNow key file only for the configured key and only when enabled.</summary>
[Trait("Category", "Integration")]
public sealed class IndexNowKeyEndpointIntegrationTests
{
    private const string Key = "0123456789abcdef0123456789abcdef";
    private const string OtherKey = "fedcba9876543210fedcba9876543210";

    [Fact]
    public async Task The_key_file_returns_the_key_as_plain_text()
    {
        using var factory = CreateFactory(enabled: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/{Key}.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Key, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Another_thirty_two_character_name_returns_404()
    {
        using var factory = CreateFactory(enabled: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/{OtherKey}.txt");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_disabled_the_key_file_returns_404()
    {
        using var factory = CreateFactory(enabled: false);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/{Key}.txt");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HostingWebApplicationFactory CreateFactory(bool enabled) =>
        new(additionalSettings: new Dictionary<string, string?>
        {
            ["IndexNow:Enabled"] = enabled ? "true" : "false",
            ["IndexNow:Key"] = Key,
        });
}
