using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

/// <summary><c>/</c> against the sample database (convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HomePageIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task The_home_page_is_a_public_page_with_the_counter_strike_game_link()
    {
        using var baseFactory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Scoped<IPageHeadRenderer, SeoHeadPageHeadRenderer>())));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/", "index, follow, max-image-preview:large", "public, max-age=60, s-maxage=60");
        Assert.Contains("href=\"/cs2/\"", html, StringComparison.Ordinal);
    }
}
