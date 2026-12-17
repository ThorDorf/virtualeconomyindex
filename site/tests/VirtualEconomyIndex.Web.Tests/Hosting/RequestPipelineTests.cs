using System.Net;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>Culture, forwarded headers and response headers of the one Web host (architecture sections 3.5, 3.7 and 3.8).</summary>
public sealed class RequestPipelineTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR,fr;q=0.9")]
    [InlineData("en-GB")]
    public async Task The_culture_is_en_US_whatever_Accept_Language_says(string acceptLanguage)
    {
        var values = await HostingProbe.SendAsync(
            factory.Server,
            IPAddress.Loopback,
            new Dictionary<string, string> { ["Accept-Language"] = acceptLanguage });

        Assert.Equal("en-US", values[0]);
        Assert.Equal("en-US", values[1]);
    }

    [Fact]
    public async Task Forwarded_headers_from_the_loopback_address_are_applied()
    {
        var values = await HostingProbe.SendAsync(
            factory.Server,
            IPAddress.Loopback,
            new Dictionary<string, string> { ["X-Forwarded-For"] = "203.0.113.7", ["X-Forwarded-Proto"] = "https" });

        Assert.Equal("203.0.113.7", values[2]);
        Assert.Equal("https", values[3]);
    }

    [Fact]
    public async Task Forwarded_headers_from_the_IPv6_loopback_address_are_applied()
    {
        var values = await HostingProbe.SendAsync(
            factory.Server,
            IPAddress.IPv6Loopback,
            new Dictionary<string, string> { ["X-Forwarded-For"] = "203.0.113.7", ["X-Forwarded-Proto"] = "https" });

        Assert.Equal("203.0.113.7", values[2]);
        Assert.Equal("https", values[3]);
    }

    [Fact]
    public async Task Forwarded_headers_from_any_other_address_are_ignored()
    {
        var values = await HostingProbe.SendAsync(
            factory.Server,
            IPAddress.Parse("198.51.100.20"),
            new Dictionary<string, string> { ["X-Forwarded-For"] = "203.0.113.7", ["X-Forwarded-Proto"] = "https" });

        Assert.Equal("198.51.100.20", values[2]);
        Assert.Equal("http", values[3]);
    }

    [Fact]
    public async Task Only_the_last_forwarded_address_is_used()
    {
        var values = await HostingProbe.SendAsync(
            factory.Server,
            IPAddress.Loopback,
            new Dictionary<string, string> { ["X-Forwarded-For"] = "192.0.2.1, 203.0.113.7", ["X-Forwarded-Proto"] = "https" });

        Assert.Equal("203.0.113.7", values[2]);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/health")]
    [InlineData("/does-not-exist/")]
    public async Task Responses_carry_no_Server_and_no_Set_Cookie_header(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.False(response.Headers.Contains("Server"));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public void Kestrel_sends_no_Server_header()
    {
        var options = factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.False(options.AddServerHeader);
    }
}
