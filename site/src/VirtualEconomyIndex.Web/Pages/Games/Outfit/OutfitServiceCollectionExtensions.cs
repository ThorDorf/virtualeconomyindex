using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Outfit;

public static class OutfitServiceCollectionExtensions
{
    public static IServiceCollection AddHeroOutfits(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<HeroOutfitOptions>()
            .Bind(configuration.GetSection(HeroOutfitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddScoped<IPageSection<GameHubContext>, HeroOutfitSection>();
        return services;
    }
}
