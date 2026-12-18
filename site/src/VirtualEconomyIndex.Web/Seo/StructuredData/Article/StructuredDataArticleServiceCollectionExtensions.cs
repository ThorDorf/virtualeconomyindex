namespace VirtualEconomyIndex.Web.Seo.StructuredData.Article;

public static class StructuredDataArticleServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataArticle(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IArticleNodeBuilder, ArticleNodeBuilder>();
        return services;
    }
}
