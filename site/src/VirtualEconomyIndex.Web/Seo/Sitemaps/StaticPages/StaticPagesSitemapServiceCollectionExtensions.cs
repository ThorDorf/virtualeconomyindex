namespace VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

public static class StaticPagesSitemapServiceCollectionExtensions
{
    public static IServiceCollection AddStaticPagesSitemap(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ISitemapSectionProvider, StaticPagesSitemapProvider>();
        return services;
    }
}
