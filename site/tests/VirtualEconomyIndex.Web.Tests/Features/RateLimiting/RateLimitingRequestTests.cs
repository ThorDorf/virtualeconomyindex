using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Web.Tests.Features.RateLimiting;

/// <summary>The global <c>Pages</c> limiter per client address (architecture section 3.8).</summary>
public sealed class RateLimitingRequestTests
{
    /// <summary>A page that answers 200 without the database (the style guide, switched on below).</summary>
    private const string CheapPagePath = "/style-guide/tokens/";

    private static readonly IPAddress VisitorAddress = IPAddress.Parse("198.51.100.20");

    private static HostingWebApplicationFactory CreateFactory(int pagesPermitLimit)
    {
        return new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["RateLimiting:Pages:PermitLimit"] = pagesPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["RateLimiting:Pages:WindowSeconds"] = "3600",
            ["StyleGuide:Enabled"] = "true",
        });
    }

    [Fact]
    public async Task The_fourth_request_with_Pages_set_to_3_is_rejected()
    {
        using var factory = CreateFactory(3);

        for (var request = 0; request < 3; request++)
        {
            var allowed = await SendAsync(factory.Server, CheapPagePath, VisitorAddress);
            Assert.Equal(StatusCodes.Status200OK, allowed.Response.StatusCode);
        }

        var rejected = await SendAsync(factory.Server, CheapPagePath, VisitorAddress);

        Assert.Equal(StatusCodes.Status429TooManyRequests, rejected.Response.StatusCode);
        Assert.True(int.Parse(rejected.Response.Headers["Retry-After"].ToString(), System.Globalization.CultureInfo.InvariantCulture) > 0);
        Assert.Equal("no-store", rejected.Response.Headers["Cache-Control"].ToString());
        Assert.Equal("nosniff", rejected.Response.Headers["X-Content-Type-Options"].ToString());
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/jobs/run")]
    [InlineData("/jobs/run/")]
    [InlineData("/webhooks/discord/interactions/")]
    [InlineData("/webhooks/telegram/updates/")]
    public async Task Health_and_jobs_run_are_never_limited_by_Pages(string path)
    {
        using var factory = CreateFactory(1);

        for (var request = 0; request < 4; request++)
        {
            var context = await SendAsync(factory.Server, path, VisitorAddress);
            Assert.NotEqual(StatusCodes.Status429TooManyRequests, context.Response.StatusCode);
        }
    }

    [Fact]
    public async Task Our_own_crawl_is_not_limited_by_Pages_but_a_guessed_value_is()
    {
        using var factory = CreateFactory(1);
        var credential = factory.Services.GetRequiredService<LinkGraphCrawlerCredential>().Value;

        for (var request = 0; request < 3; request++)
        {
            var crawled = await SendAsync(factory.Server, CheapPagePath, VisitorAddress, crawlerCredential: credential);
            Assert.Equal(StatusCodes.Status200OK, crawled.Response.StatusCode);
        }

        var first = await SendAsync(factory.Server, CheapPagePath, VisitorAddress, crawlerCredential: "guess");
        var second = await SendAsync(factory.Server, CheapPagePath, VisitorAddress, crawlerCredential: "guess");

        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status429TooManyRequests, second.Response.StatusCode);
    }

    [Fact]
    public async Task A_not_found_page_counts_once()
    {
        using var factory = CreateFactory(2);

        var first = await SendAsync(factory.Server, "/does-not-exist/", VisitorAddress);
        var second = await SendAsync(factory.Server, "/does-not-exist/", VisitorAddress);

        Assert.Equal(StatusCodes.Status404NotFound, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status404NotFound, second.Response.StatusCode);
    }

    [Fact]
    public async Task Two_addresses_forwarded_from_the_loopback_address_have_separate_budgets()
    {
        using var factory = CreateFactory(1);

        var first = await SendAsync(factory.Server, CheapPagePath, IPAddress.Loopback, "203.0.113.7");
        var second = await SendAsync(factory.Server, CheapPagePath, IPAddress.Loopback, "203.0.113.8");
        var firstAgain = await SendAsync(factory.Server, CheapPagePath, IPAddress.Loopback, "203.0.113.7");

        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status200OK, second.Response.StatusCode);
        Assert.Equal(StatusCodes.Status429TooManyRequests, firstAgain.Response.StatusCode);
    }

    [Fact]
    public async Task A_forwarded_address_from_a_non_loopback_connection_is_ignored()
    {
        using var factory = CreateFactory(1);

        var first = await SendAsync(factory.Server, CheapPagePath, VisitorAddress, "203.0.113.7");
        var second = await SendAsync(factory.Server, CheapPagePath, VisitorAddress, "203.0.113.8");

        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status429TooManyRequests, second.Response.StatusCode);
    }

    private static Task<HttpContext> SendAsync(TestServer server, string path, IPAddress remoteAddress, string? forwardedFor = null, string? crawlerCredential = null)
    {
        return server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = path;
            context.Connection.RemoteIpAddress = remoteAddress;
            if (forwardedFor is not null)
            {
                context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            }

            if (crawlerCredential is not null)
            {
                context.Request.Headers[LinkGraphCrawlerCredential.HeaderName] = crawlerCredential;
            }
        });
    }
}
