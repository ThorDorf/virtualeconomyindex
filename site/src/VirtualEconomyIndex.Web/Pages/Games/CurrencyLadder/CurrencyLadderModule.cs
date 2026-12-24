using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>Registers the currency ladder of the game hub.</summary>
public sealed class CurrencyLadderModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<CurrencyLadderOptions>()
            .Bind(configuration.GetSection(CurrencyLadderOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddMarketMapQuery(configuration);
        services.TryAddScoped<ComparedCurrencyReader>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, CurrencyLadderSection>());
    }
}
