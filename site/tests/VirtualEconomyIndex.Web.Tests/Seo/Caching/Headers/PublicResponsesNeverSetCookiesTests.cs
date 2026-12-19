using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Features.PlaceholderHomePage;
using VirtualEconomyIndex.Web.Tests.Hosting;
using Xunit.Abstractions;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

/// <summary>
/// Every public route without parameters, requested without and with the visitor cookies, sets no cookie, is
/// <c>public</c> and is byte-identical (decision HOST-2, architecture sections 3.5 and 3.6).
/// </summary>
[Trait("Category", "Integration")]
public sealed class PublicResponsesNeverSetCookiesTests(ITestOutputHelper output)
{
    public const string VisitorCookies = "theme=light; display-currency=EUR; advertising-free=1";

    /// <summary>
    /// The prefixes of task SEO-009 step 6, plus <c>/owner</c> and <c>/jobs</c> (private, <c>no-store</c> in
    /// architecture section 3.3) and <c>/testing</c> (endpoints of this test assembly only, never in production).
    /// </summary>
    private static readonly string[] ExcludedPrefixes =
    [
        "/account", "/search", "/health", "/go", "/share", "/webhooks", "/errors", "/style-guide",
        "/owner", "/jobs", "/testing",
    ];

    private static List<(string Path, RouteEndpoint Endpoint)> PublicParameterlessEndpoints(IServiceProvider services)
    {
        return services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.Parameters.Count == 0)
            .Where(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is not { } methods
                || methods.HttpMethods.Count == 0
                || methods.HttpMethods.Contains(HttpMethods.Get, StringComparer.OrdinalIgnoreCase))
            .Select(endpoint => ("/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/'), endpoint))
            .Where(entry => !ExcludedPrefixes.Any(prefix => entry.Item1.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    /// <summary>
    /// The placeholder home page (FND) is a minimal endpoint, not a <c>PublicPageModel</c>, and sends no
    /// <c>Cache-Control</c>; it is exempt from that one assertion until the real home page replaces it.
    /// </summary>
    private static bool IsPlaceholderHomePage(string path, RouteEndpoint endpoint) =>
        path == PlaceholderHomePageModule.Path && endpoint.Order == PlaceholderHomePageModule.RouteOrder;

    private static bool IsServerError(HttpResponseMessage response) => (int)response.StatusCode >= 500;

    [Fact]
    public async Task Public_responses_set_no_cookie_are_public_and_identical_for_every_visitor()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

        var endpoints = PublicParameterlessEndpoints(factory.Services);
        Assert.NotEmpty(endpoints);

        foreach (var (path, endpoint) in endpoints.DistinctBy(entry => entry.Path, StringComparer.Ordinal))
        {
            output.WriteLine($"{path} ({endpoint.DisplayName})");

            using var withoutCookies = await client.GetAsync(path);
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.TryAddWithoutValidation("Cookie", VisitorCookies);
            using var withCookies = await client.SendAsync(request);

            Assert.False(withoutCookies.Headers.Contains("Set-Cookie"), $"{path} sets a cookie.");
            Assert.False(withCookies.Headers.Contains("Set-Cookie"), $"{path} sets a cookie when cookies are sent.");

            // This host has no database. A route that reads the database fails for both requests alike, and its error
            // page differs per request, so only the cookie rule above is checked for it.
            if (IsServerError(withoutCookies) || IsServerError(withCookies))
            {
                Assert.True(IsServerError(withoutCookies) && IsServerError(withCookies), $"{path} fails for one visitor only.");
                output.WriteLine($"  {(int)withoutCookies.StatusCode}: needs the database, body and Cache-Control not compared.");
                continue;
            }

            Assert.Equal(await withoutCookies.Content.ReadAsByteArrayAsync(), await withCookies.Content.ReadAsByteArrayAsync());

            if (!IsPlaceholderHomePage(path, endpoint))
            {
                foreach (var response in new[] { withoutCookies, withCookies })
                {
                    var cacheControl = response.Headers.CacheControl?.ToString() ?? string.Empty;
                    Assert.True(cacheControl.StartsWith("public", StringComparison.Ordinal), $"{path} sends Cache-Control '{cacheControl}'.");
                }
            }
        }
    }
}
