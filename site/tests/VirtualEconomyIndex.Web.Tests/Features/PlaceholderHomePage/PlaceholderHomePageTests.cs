using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Features.PlaceholderHomePage;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.PlaceholderHomePage;

public sealed class PlaceholderHomePageTests
{
    [Fact]
    public async Task The_home_page_is_the_placeholder()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>Virtual Economy Index</title>", body, StringComparison.Ordinal);
        Assert.Contains("<meta name=\"robots\" content=\"noindex\">", body, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", body, StringComparison.OrdinalIgnoreCase);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Title_and_message_come_from_configuration_and_are_encoded()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["PlaceholderHomePage:Title"] = "Index <test>",
            ["PlaceholderHomePage:Message"] = "Coming & going",
        });
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync(new Uri("/", UriKind.Relative));

        Assert.Contains("<title>Index &lt;test&gt;</title>", body, StringComparison.Ordinal);
        Assert.Contains("<p>Coming &amp; going</p>", body, StringComparison.Ordinal);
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
    public async Task A_disabled_placeholder_maps_nothing()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?>
        {
            ["PlaceholderHomePage:Enabled"] = "false",
        });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
