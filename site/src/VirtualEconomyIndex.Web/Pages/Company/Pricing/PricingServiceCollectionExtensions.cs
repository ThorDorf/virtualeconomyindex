using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

public static class PricingServiceCollectionExtensions
{
    /// <summary>Registers the pricing page's options, footer link and sitemap path (task WEB-053).</summary>
    public static IServiceCollection AddCompanyPricing(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<PricingPageOptions>().Bind(configuration.GetSection(PricingPageOptions.SectionName));
        services.AddLocalization();
        services.AddScoped<INavigationEntryProvider, PricingNavigationEntryProvider>();
        services.AddScoped<IStaticSitemapPathSource, PricingSitemapPathSource>();
        return services;
    }
}
