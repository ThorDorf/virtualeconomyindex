using System.Net;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Policies;

/// <summary>The policies in the one Web host: second request served from the cache, eviction by tag, configuration.</summary>
[Trait("Category", "Integration")]
public sealed class OutputCachePoliciesIntegrationTests
{
    [Fact]
    public async Task A_cached_page_is_served_without_the_handler_until_its_tag_is_evicted()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();
        var counter = CachedPageCallCounter.Instance;
        var before = counter.Count;

        var first = await client.GetStringAsync(CachedPageEndpointModule.CachedPath);
        var second = await client.GetStringAsync(CachedPageEndpointModule.CachedPath);

        Assert.Equal(first, second);
        Assert.Equal(before + 1, counter.Count);

        var store = factory.Services.GetRequiredService<IOutputCacheStore>();
        await store.EvictByTagAsync(CachedPageEndpointModule.Tag, CancellationToken.None);
        var third = await client.GetStringAsync(CachedPageEndpointModule.CachedPath);

        Assert.NotEqual(first, third);
        Assert.Equal(before + 2, counter.Count);
    }

    [Fact]
    public async Task Different_query_strings_are_cached_separately()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();
        var before = CachedPageCallCounter.Instance.Count;

        await client.GetStringAsync(CachedPageEndpointModule.CachedPath + "?page=2");
        await client.GetStringAsync(CachedPageEndpointModule.CachedPath + "?page=3");
        await client.GetStringAsync(CachedPageEndpointModule.CachedPath + "?page=2");

        Assert.Equal(before + 2, CachedPageCallCounter.Instance.Count);
    }

    [Fact]
    public async Task A_response_that_sets_a_cookie_is_not_cached()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();
        var before = CachedPageCallCounter.Instance.Count;

        await client.GetStringAsync(CachedPageEndpointModule.CookiePath);
        await client.GetStringAsync(CachedPageEndpointModule.CookiePath);

        Assert.Equal(before + 2, CachedPageCallCounter.Instance.Count);
    }

    [Fact]
    public async Task A_response_with_status_500_or_above_is_not_cached()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();
        var before = CachedPageCallCounter.Instance.Count;

        await client.GetAsync(CachedPageEndpointModule.ErrorPath);
        await client.GetAsync(CachedPageEndpointModule.ErrorPath);

        Assert.Equal(before + 2, CachedPageCallCounter.Instance.Count);
    }

    [Fact]
    public async Task A_missing_page_shows_the_not_found_page_every_time()
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();

        for (var visit = 0; visit < 3; visit++)
        {
            using var response = await client.GetAsync(CachedPageEndpointModule.MissingPath);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Contains("<h1", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_shipped_defaults_are_those_of_architecture_section_3_3()
    {
        using var factory = new HostingWebApplicationFactory();
        var policies = factory.Services.GetRequiredService<IOptions<CachingOptions>>().Value.Policies;

        Assert.Equal(OutputCachePolicyNames.All.Count, policies.Count);
        Assert.Equal(60, policies[OutputCachePolicyNames.Home].DurationSeconds);
        Assert.Equal(300, policies[OutputCachePolicyNames.ItemPage].SharedMaximumAgeSeconds);
        Assert.Equal(60, policies[OutputCachePolicyNames.ItemPage].BrowserMaximumAgeSeconds);
        Assert.Equal(86400, policies[OutputCachePolicyNames.ItemPage].StaleWhileRevalidateSeconds);
        Assert.Equal(3600, policies[OutputCachePolicyNames.Sitemap].BrowserMaximumAgeSeconds);
        Assert.Equal(86400, policies[OutputCachePolicyNames.ShareCard].DurationSeconds);
    }

    [Fact]
    public async Task Changing_the_configured_duration_changes_the_policy_without_a_code_change()
    {
        var disabled = new Dictionary<string, string?> { ["Caching:Policies:ItemPage:DurationSeconds"] = "0" };
        using var factory = new HostingWebApplicationFactory(additionalSettings: disabled);
        using var client = factory.CreateClient();
        var before = CachedPageCallCounter.Instance.Count;

        await client.GetStringAsync(CachedPageEndpointModule.CachedPath);
        await client.GetStringAsync(CachedPageEndpointModule.CachedPath);

        Assert.Equal(before + 2, CachedPageCallCounter.Instance.Count);
        Assert.Equal(0, factory.Services.GetRequiredService<IOptions<CachingOptions>>().Value.Policies[OutputCachePolicyNames.ItemPage].DurationSeconds);
    }
}
