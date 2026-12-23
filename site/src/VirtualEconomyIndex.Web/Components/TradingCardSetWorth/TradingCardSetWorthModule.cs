using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Pricing.PriceConfirmation;

namespace VirtualEconomyIndex.Web.Components.TradingCardSetWorth;

/// <summary>Binds the options of <see cref="TradingCardSetWorthViewComponent"/>.</summary>
public sealed class TradingCardSetWorthModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddPriceConfirmation(configuration);
        services
            .AddOptions<TradingCardSetWorthOptions>()
            .Bind(configuration.GetSection(TradingCardSetWorthOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
