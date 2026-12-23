using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Games.TradeUnit;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Features.TradeUnits;

public static class TradeUnitsServiceCollectionExtensions
{
    public static IServiceCollection AddTradeUnits(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<TradeUnitOptions>()
            .Bind(configuration.GetSection(TradeUnitOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddHttpContextAccessor();
        services.AddScoped<ITradeUnit, TradeUnit>();
        services.AddScoped<IPageSection<GameHubContext>, TradeUnitSection>();
        return services;
    }
}
