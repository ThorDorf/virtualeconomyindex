using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Tests.Seo.QueryParameters;

public sealed class QueryParametersModuleTests
{
    [Fact]
    public void The_canonical_path_builder_is_registered()
    {
        var services = new ServiceCollection();
        services.AddSeoQueryParameters(new ConfigurationBuilder().Build());

        using var provider = services.BuildServiceProvider();
        Assert.IsType<CanonicalPathBuilder>(provider.GetRequiredService<ICanonicalPathBuilder>());
    }
}
