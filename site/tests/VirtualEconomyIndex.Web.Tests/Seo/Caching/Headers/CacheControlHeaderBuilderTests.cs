using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

public sealed class CacheControlHeaderBuilderTests
{
    private static readonly string FragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.SeoCaching.json");

    /// <summary>The builder over the shipped configuration fragment <c>Configuration/Web.SeoCaching.json</c>.</summary>
    private static CacheControlHeaderBuilder ShippedBuilder()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(FragmentPath, optional: false).Build();
        var options = new CachingOptions();
        configuration.GetSection(CachingOptions.SectionName).Bind(options);
        return new CacheControlHeaderBuilder(Options.Create(options));
    }

    [Theory]
    [InlineData(OutputCachePolicyNames.Home, "public, max-age=60, s-maxage=60")]
    [InlineData(OutputCachePolicyNames.GameHub, "public, max-age=60, s-maxage=120")]
    [InlineData(OutputCachePolicyNames.ItemList, "public, max-age=60, s-maxage=300")]
    [InlineData(OutputCachePolicyNames.ItemPage, "public, max-age=60, s-maxage=300, stale-while-revalidate=86400")]
    [InlineData(OutputCachePolicyNames.Marketplace, "public, max-age=60, s-maxage=600")]
    [InlineData(OutputCachePolicyNames.Index, "public, max-age=60, s-maxage=300")]
    [InlineData(OutputCachePolicyNames.Tool, "public, max-age=60, s-maxage=300")]
    [InlineData(OutputCachePolicyNames.Editorial, "public, max-age=60, s-maxage=3600")]
    [InlineData(OutputCachePolicyNames.Sitemap, "public, max-age=3600, s-maxage=3600")]
    [InlineData(OutputCachePolicyNames.ShareCard, "public, max-age=86400, s-maxage=86400")]
    public void Each_policy_gives_the_value_of_architecture_section_3_3(string policyName, string expected)
    {
        Assert.Equal(expected, ShippedBuilder().Build(policyName));
    }

    [Fact]
    public void Stale_while_revalidate_is_present_only_for_the_item_page_policy()
    {
        var builder = ShippedBuilder();

        var withStaleWhileRevalidate = OutputCachePolicyNames.All
            .Where(policyName => builder.Build(policyName).Contains("stale-while-revalidate", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal([OutputCachePolicyNames.ItemPage], withStaleWhileRevalidate);
    }

    [Fact]
    public void The_values_come_from_configuration()
    {
        var options = new CachingOptions();
        options.Policies[OutputCachePolicyNames.Tool] = new CachePolicyOptions
        {
            BrowserMaximumAgeSeconds = 5,
            SharedMaximumAgeSeconds = 7,
            StaleWhileRevalidateSeconds = 11,
        };

        var value = new CacheControlHeaderBuilder(Options.Create(options)).Build(OutputCachePolicyNames.Tool);

        Assert.Equal("public, max-age=5, s-maxage=7, stale-while-revalidate=11", value);
    }

    [Fact]
    public void An_unknown_policy_name_throws()
    {
        Assert.Throws<ArgumentException>(() => ShippedBuilder().Build("Unknown"));
    }

    [Fact]
    public void The_fixed_values_are_those_of_architecture_section_3_3()
    {
        Assert.Equal("private, no-store", CacheControlHeaderBuilder.PrivateNoStore);
        Assert.Equal("public, s-maxage=60", CacheControlHeaderBuilder.NotFound);
    }

    [Fact]
    public void The_registration_resolves_the_builder_and_the_middleware_order_400()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile(FragmentPath, optional: false).Build();
        var services = new ServiceCollection().AddOutputCachePolicies(configuration).AddCacheHeaders(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<CacheControlHeaderBuilder>(provider.GetRequiredService<ICacheControlHeaderBuilder>());
        var registration = Assert.Single(provider.GetServices<VirtualEconomyIndex.Web.Seo.Pipeline.ISeoMiddlewareRegistration>());
        Assert.Equal(400, registration.Order);
    }
}
