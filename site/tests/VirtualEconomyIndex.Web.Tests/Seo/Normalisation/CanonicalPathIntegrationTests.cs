using System.Net;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Normalisation;

/// <summary>The one Web host answers a non-canonical URL with one 301 to the final URL.</summary>
[Trait("Category", "Integration")]
public sealed class CanonicalPathIntegrationTests
{
    [Fact]
    public async Task A_non_canonical_url_gets_one_301_and_the_target_does_not_redirect_again()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        using var first = await client.GetAsync("/CS2/Items/AK-47-Redline?page=1");
        Assert.Equal(HttpStatusCode.MovedPermanently, first.StatusCode);
        Assert.Equal("/cs2/items/ak-47-redline/", first.Headers.GetValues("Location").Single());

        using var second = await client.GetAsync(first.Headers.Location);
        Assert.NotEqual(HttpStatusCode.MovedPermanently, second.StatusCode);
        Assert.NotEqual(HttpStatusCode.Found, second.StatusCode);
        Assert.False(second.Headers.Contains("Location"));
    }
}
