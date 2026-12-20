using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

public static class LegalDocumentServiceCollectionExtensions
{
    /// <summary>Registers the cookie register reader, the two short code resolvers of the legal pages and the static sitemap paths.</summary>
    public static IServiceCollection AddLegalDocument(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddScoped<ICookieRegisterReader, CookieRegisterReader>();
        services.AddScoped<IShortCodeResolver, CookieRegisterShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, UserAgentShortCodeResolver>();
        services.AddScoped<IStaticSitemapPathSource, LegalDocumentStaticSitemapPathSource>();
        return services;
    }
}
