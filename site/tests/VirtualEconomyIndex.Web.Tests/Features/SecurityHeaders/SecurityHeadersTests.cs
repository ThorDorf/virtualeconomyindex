using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.SecurityHeaders;

/// <summary>The security headers of architecture section 3.8 on every response.</summary>
public sealed class SecurityHeadersTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("/health")]
    [InlineData("/does-not-exist/")]
    [InlineData("/")]
    public async Task Every_response_carries_the_security_headers(string path)
    {
        var context = await SendAsync(path, IPAddress.Loopback, forwardedProto: null);
        var headers = context.Response.Headers;

        Assert.Equal("nosniff", headers["X-Content-Type-Options"].ToString());
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"].ToString());
        Assert.Equal("geolocation=(), camera=(), microphone=()", headers["Permissions-Policy"].ToString());
        var policy = headers["Content-Security-Policy"].ToString();
        Assert.StartsWith("default-src 'self'; script-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("img-src 'self' data: https://community.akamai.steamstatic.com https://community.cloudflare.steamstatic.com https://cards.scryfall.io ", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_not_found_response_keeps_its_status()
    {
        var context = await SendAsync("/does-not-exist/", IPAddress.Loopback, forwardedProto: null);

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task Strict_Transport_Security_is_sent_only_over_HTTPS()
    {
        var plain = await SendAsync("/", IPAddress.Loopback, forwardedProto: null);
        var secure = await SendAsync("/", IPAddress.Loopback, forwardedProto: "https");

        Assert.False(plain.Response.Headers.ContainsKey("Strict-Transport-Security"));
        Assert.Equal("max-age=31536000; includeSubDomains", secure.Response.Headers["Strict-Transport-Security"].ToString());
    }

    [Fact]
    public async Task Additional_sources_appear_only_when_an_advertising_network_is_switched_on()
    {
        var sources = new Dictionary<string, string?>
        {
            ["Security:ContentSecurityPolicy:AdditionalScriptSources:0"] = "https://advertising.example",
        };
        using var withoutAdvertising = new HostingWebApplicationFactory(additionalSettings: sources);
        using var withAdvertising = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>(sources)
        {
            ["Advertising:Enabled"] = "true",
            ["Advertising:Network"] = "AdSense",
            ["Advertising:Networks:AdSense:PublisherIdentifier"] = "pub-0000000000000000",
            ["Advertising:Networks:AdSense:AdUnitIdentifier"] = "1234567890",
        });

        var off = await SendAsync(withoutAdvertising.Server, "/", IPAddress.Loopback, forwardedProto: null);
        var on = await SendAsync(withAdvertising.Server, "/", IPAddress.Loopback, forwardedProto: null);

        Assert.DoesNotContain("https://advertising.example", off.Response.Headers["Content-Security-Policy"].ToString(), StringComparison.Ordinal);
        var scriptSources = on.Response.Headers["Content-Security-Policy"].ToString()
            .Split("; ")
            .Single(directive => directive.StartsWith("script-src ", StringComparison.Ordinal))
            .Split(' ');
        Assert.Equal("'self'", scriptSources[1]);
        Assert.Contains("https://advertising.example", scriptSources);
    }

    private Task<HttpContext> SendAsync(string path, IPAddress remoteAddress, string? forwardedProto)
        => SendAsync(factory.Server, path, remoteAddress, forwardedProto);

    private static Task<HttpContext> SendAsync(TestServer server, string path, IPAddress remoteAddress, string? forwardedProto)
    {
        return server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = path;
            context.Connection.RemoteIpAddress = remoteAddress;
            if (forwardedProto is not null)
            {
                context.Request.Headers["X-Forwarded-For"] = "203.0.113.7";
                context.Request.Headers["X-Forwarded-Proto"] = forwardedProto;
            }
        });
    }
}
