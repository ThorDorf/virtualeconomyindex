using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.TradingCardSets;

/// <summary>Registers the page of a complete set of cards.</summary>
public sealed class TradingCardSetModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<TradingCardSetOptions>()
            .Bind(configuration.GetSection(TradingCardSetOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<TradingCardSetPageBuilder>();
    }
}
