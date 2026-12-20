using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Features.PlaceholderHomePage;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.PlaceholderHomePage;

/// <summary>
/// The placeholder endpoint of <c>GET /</c>. The real home page (a Razor page of order 0, WEB-008) now wins the route,
/// so the placeholder's endpoint is found in the endpoint data source and called directly.
/// </summary>
public sealed class PlaceholderHomePageTests
{
    [Fact]
    public async Task The_placeholder_is_a_static_noindex_document_without_script_or_cookie()
    {
        using var factory = new HostingWebApplicationFactory();

        var response = await InvokePlaceholderAsync(factory);

        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.StartsWith("text/html", response.ContentType, StringComparison.Ordinal);
        Assert.Contains("<title>Virtual Economy Index</title>", response.Body, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"robots\" content=\"noindex\">", response.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", response.Body, StringComparison.OrdinalIgnoreCase);
        Assert.False(response.HasSetCookie);
    }

    [Fact]
    public async Task Title_and_message_come_from_configuration_and_are_encoded()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["PlaceholderHomePage:Title"] = "Index <test>",
            ["PlaceholderHomePage:Message"] = "Coming & going",
        });

        var response = await InvokePlaceholderAsync(factory);

        Assert.Contains("<title>Index &lt;test&gt;</title>", response.Body, StringComparison.Ordinal);
        Assert.Contains("<p>Coming &amp; going</p>", response.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void The_home_endpoint_has_route_order_1000()
    {
        using var factory = new HostingWebApplicationFactory();
        _ = factory.Server;

        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        var home = Assert.Single(endpoints, endpoint => endpoint.RoutePattern.RawText == PlaceholderHomePageModule.Path);
        Assert.Equal(1000, home.Order);
    }

    [Fact]
    public void A_disabled_placeholder_maps_nothing()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["PlaceholderHomePage:Enabled"] = "false",
        });
        _ = factory.Server;

        Assert.Empty(FindPlaceholderEndpoints(factory));
    }

    private static IEnumerable<RouteEndpoint> FindPlaceholderEndpoints(HostingWebApplicationFactory factory) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText == PlaceholderHomePageModule.Path
                && endpoint.Order == PlaceholderHomePageModule.RouteOrder);

    private static async Task<PlaceholderResponse> InvokePlaceholderAsync(HostingWebApplicationFactory factory)
    {
        _ = factory.Server;
        var endpoint = Assert.Single(FindPlaceholderEndpoints(factory));
        using var scope = factory.Services.CreateScope();
        using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = PlaceholderHomePageModule.Path;
        context.Response.Body = body;

        await endpoint.RequestDelegate!(context);

        return new PlaceholderResponse(
            context.Response.StatusCode,
            context.Response.ContentType ?? string.Empty,
            System.Text.Encoding.UTF8.GetString(body.ToArray()),
            context.Response.Headers.ContainsKey("Set-Cookie"));
    }

    private sealed record PlaceholderResponse(int StatusCode, string ContentType, string Body, bool HasSetCookie);
}
