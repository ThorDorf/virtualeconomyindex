namespace VirtualEconomyIndex.Web.Seo.Sitemaps.ProgrammaticPages;

public static class ProgrammaticPagesSitemapServiceCollectionExtensions
{
    public static IServiceCollection AddProgrammaticPagesSitemap(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ISitemapSectionProvider, ProgrammaticPagesSitemapProvider>();
        return services;
    }
}
