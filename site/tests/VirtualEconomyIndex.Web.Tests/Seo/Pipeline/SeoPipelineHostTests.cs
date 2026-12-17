using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Pipeline;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.Pipeline;

/// <summary>The module registers itself in the one Web host and reads <c>Configuration/Web.Seo.json</c>.</summary>
public sealed class SeoPipelineHostTests
{
    [Fact]
    public void The_host_builds_absolute_urls_from_the_configured_origin_and_has_the_pipeline_filter()
    {
        using var factory = new HostingWebApplicationFactory();
        _ = factory.Server;

        var builder = factory.Services.GetRequiredService<IAbsoluteUrlBuilder>();
        Assert.Equal("https://virtualeconomyindex.com/cs2/", builder.Build("/cs2/"));
        Assert.Contains(factory.Services.GetServices<IStartupFilter>(), filter => filter is SeoPipelineStartupFilter);
    }
}
