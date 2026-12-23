using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

public sealed class SteamFeeCalculatorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<IToolDescriptor, SteamFeeCalculatorToolDescriptor>();
        services.AddScoped<IToolHighlight, SteamFeeHighlight>();
    }
}
