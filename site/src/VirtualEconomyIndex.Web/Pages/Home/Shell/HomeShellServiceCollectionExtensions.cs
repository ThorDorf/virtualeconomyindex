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
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IStaticSitemapPathSource, HomeStaticSitemapPathSource>();
        return services;
    }
}
