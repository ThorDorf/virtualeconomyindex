using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.DefinedTerm;

public sealed class StructuredDataDefinedTermRegistrationTests
{
    [Fact]
    public void The_module_registers_the_defined_term_node_builder()
    {
        var configuration = new ConfigurationBuilder().Build();
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        var services = new ServiceCollection();
        services.AddSingleton(options);
        services.AddSingleton<IAbsoluteUrlBuilder>(new AbsoluteUrlBuilder(options));
        services.AddSingleton<StructuredDataIdentifiers>();
        services.AddSingleton<IWebPageNodeBuilder, WebPageNodeBuilder>();
        services.AddStructuredDataDefinedTerm(configuration);

        using var provider = services.BuildServiceProvider();
        var builder = provider.GetRequiredService<IDefinedTermNodeBuilder>();

        Assert.IsType<DefinedTermNodeBuilder>(builder);
    }
}
