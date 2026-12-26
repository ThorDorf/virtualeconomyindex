using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;

/// <summary>Registers the currency exchange. Its games and currencies are those of the <c>CurrencyLadder</c> configuration section.</summary>
public sealed class CurrencyExchangeModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.AddMarketMapQuery(configuration);
        services.AddGameListQuery(configuration);
        services.TryAddScoped<CurrencyExchangeBuilder>();
    }
}
