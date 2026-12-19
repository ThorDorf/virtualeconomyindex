using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.ProfilePage;

public sealed class StructuredDataProfilePageRegistrationTests
{
    [Fact]
    public void The_module_registers_the_profile_page_node_builder()
    {
        var configuration = new ConfigurationBuilder().Build();
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        var services = new ServiceCollection();
        services.AddSingleton(options);
        services.AddSingleton<IAbsoluteUrlBuilder>(new AbsoluteUrlBuilder(options));
        services.AddSingleton<StructuredDataIdentifiers>();
        services.AddSingleton<IWebPageNodeBuilder, WebPageNodeBuilder>();
        services.AddStructuredDataProfilePage(configuration);

        using var provider = services.BuildServiceProvider();
        var builder = provider.GetRequiredService<IProfilePageNodeBuilder>();

        Assert.IsType<ProfilePageNodeBuilder>(builder);
    }
}
