using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Features.Advertising.AdsTxt;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>Task MON-003: who may sell advertising space on the site.</summary>
public sealed class AdsTxtTests
{
    [Fact]
    public async Task As_shipped_nobody_may_sell_space()
    {
        using var response = await GetAsync([]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain; charset=utf-8", response.Content.Headers.ContentType?.ToString());
        Assert.Equal("public, max-age=3600", response.Headers.CacheControl?.ToString());
        Assert.Equal("placeholder.example.com, placeholder, DIRECT, placeholder\nOWNERDOMAIN=virtualeconomyindex.com\n", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_lines_of_a_network_replace_the_placeholder()
    {
        using var response = await GetAsync(new()
        {
            ["Advertising:AdsTxt:Mode"] = "Inline",
            ["Advertising:AdsTxt:Lines:0"] = "google.com, pub-0000000000000000, DIRECT, f08c47fec0942fa0",
        });

        Assert.Equal("google.com, pub-0000000000000000, DIRECT, f08c47fec0942fa0\nOWNERDOMAIN=virtualeconomyindex.com\n", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_AdSense_account_is_named_as_soon_as_it_is_known()
    {
        using var response = await GetAsync(new() { ["Advertising:Networks:AdSense:PublisherIdentifier"] = "pub-0000000000000000" });

        Assert.Equal("google.com, pub-0000000000000000, DIRECT, f08c47fec0942fa0\nOWNERDOMAIN=virtualeconomyindex.com\n", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_network_may_keep_the_file()
    {
        using var response = await GetAsync(new()
        {
            ["Advertising:AdsTxt:Mode"] = "Redirect",
            ["Advertising:AdsTxt:RedirectUrl"] = "https://network.example/ads.txt",
        });

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("https://network.example/ads.txt", response.Headers.Location?.ToString());
    }

    private static async Task<HttpResponseMessage> GetAsync(Dictionary<string, string?> settings)
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: settings);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        return await client.GetAsync(AdsTxtEndpointModule.Path);
    }
}
