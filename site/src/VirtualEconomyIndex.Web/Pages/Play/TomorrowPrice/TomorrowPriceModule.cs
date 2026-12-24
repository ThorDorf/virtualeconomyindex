using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>Registers the question after a daily round: will this item cost more tomorrow?</summary>
public sealed class TomorrowPriceModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services
            .AddOptions<TomorrowPriceOptions>()
            .Bind(configuration.GetSection(TomorrowPriceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddQueryInfrastructure(configuration);
        services.AddDailyClosesQuery(configuration);
        services.TryAddScoped<TomorrowPrices>();
    }
}
