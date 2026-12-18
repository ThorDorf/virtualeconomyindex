using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Article;

public sealed class StructuredDataArticleRegistrationTests
{
    [Fact]
    public void The_module_registers_the_article_node_builder()
    {
        var configuration = new ConfigurationBuilder().Build();
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        var services = new ServiceCollection();
        services.AddSingleton(options);
        services.AddSingleton<IAbsoluteUrlBuilder>(new AbsoluteUrlBuilder(options));
        services.AddSingleton<StructuredDataIdentifiers>();
        services.AddStructuredDataArticle(configuration);

        using var provider = services.BuildServiceProvider();
        var builder = provider.GetRequiredService<IArticleNodeBuilder>();

        Assert.IsType<ArticleNodeBuilder>(builder);
    }
}
