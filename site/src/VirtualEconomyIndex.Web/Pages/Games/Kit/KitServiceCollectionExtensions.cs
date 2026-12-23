using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Kit;

public static class KitServiceCollectionExtensions
{
    public static IServiceCollection AddGameKit(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<GameKitOptions>()
            .Bind(configuration.GetSection(GameKitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddScoped<IPageSection<GameHubContext>, GameKitSection>();
        return services;
    }
}
