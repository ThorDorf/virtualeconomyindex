using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.TradingCard;

/// <summary>Registers the drawn trading cards; found by assembly scanning.</summary>
public sealed class TradingCardModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<TradingCardOptions>()
            .Bind(configuration.GetSection(TradingCardOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<TradingCardFactory>();
    }
}
