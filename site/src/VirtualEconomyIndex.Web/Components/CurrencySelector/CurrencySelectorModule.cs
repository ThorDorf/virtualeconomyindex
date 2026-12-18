using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.CurrencySelector;

/// <summary>Registers and validates <see cref="CurrencySelectorOptions"/>; found by assembly scanning, so no central list is edited.</summary>
public sealed class CurrencySelectorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCurrencySelector(configuration);
    }
}
