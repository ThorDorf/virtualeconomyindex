namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

public static class SitemapsServiceCollectionExtensions
{
    public static IServiceCollection AddSitemaps(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<SitemapOptions>()
            .Bind(configuration.GetSection(SitemapOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<SitemapFileCatalogue>();
        services.AddScoped<SitemapXmlWriter>();
        return services;
    }
}
