using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

public sealed class ProfitCalculatorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<IToolDescriptor, ProfitCalculatorToolDescriptor>();
        services.AddScoped<ProfitOpening>();
        services.AddScoped<IToolHighlight, ProfitHighlight>();
        services.AddScoped<ProfitTrades>();
    }
}
