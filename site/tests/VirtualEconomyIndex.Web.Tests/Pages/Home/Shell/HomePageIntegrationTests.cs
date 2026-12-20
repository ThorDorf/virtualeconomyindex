using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

/// <summary><c>/</c> against the sample database (convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HomePageIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task The_home_page_is_a_public_page_with_no_link_to_the_unbuilt_counter_strike_hub()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/", "index, follow, max-image-preview:large", "public, max-age=60, s-maxage=60");
        // No feature registers the Counter-Strike 2 hub yet (WEB-017), so /cs2/ answers 404 and the page must not link to it.
        // When the hub registers its game menu entry, this expectation turns into Assert.Contains.
        Assert.DoesNotContain("href=\"/cs2/\"", html, StringComparison.Ordinal);
    }
}
