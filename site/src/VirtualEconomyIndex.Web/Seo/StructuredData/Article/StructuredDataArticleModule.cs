using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Article;

/// <summary>Registers the <c>Article</c> node builder for article, release and methodology pages.</summary>
public sealed class StructuredDataArticleModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataArticle(configuration);
    }
}
