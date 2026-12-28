using VirtualEconomyIndex.Data.Queries.Pricing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

public static class HomeShellServiceCollectionExtensions
{
    public static IServiceCollection AddHomeShell(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<HomeShellOptions>()
            .Bind(configuration.GetSection(HomeShellOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddWeeklyMovesQuery(configuration);
        services.TryAddScoped<HomeStageBuilder>();
        services.TryAddScoped<HomeOfferReader>();
        services.AddLocalization();
        services.AddScoped<IStaticSitemapPathSource, HomeStaticSitemapPathSource>();
        return services;
    }
}
