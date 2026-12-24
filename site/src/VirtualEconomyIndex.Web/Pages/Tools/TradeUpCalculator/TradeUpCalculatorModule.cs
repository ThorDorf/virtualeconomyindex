using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

public sealed class TradeUpCalculatorModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IToolDescriptor, TradeUpCalculatorToolDescriptor>();
        services.AddScoped<IToolHighlight, TradeUpHighlight>();
        services.AddScoped<TradeUpOffers>();
        services
            .AddOptions<TradeUpCalculatorOptions>()
            .Bind(configuration.GetSection(TradeUpCalculatorOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
