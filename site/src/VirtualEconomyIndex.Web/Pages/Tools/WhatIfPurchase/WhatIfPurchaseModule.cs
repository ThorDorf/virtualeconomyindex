using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

public sealed class WhatIfPurchaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        foreach (var game in configuration.GetSection(WhatIfPurchaseOptions.SectionName + ":" + nameof(WhatIfPurchaseOptions.Games)).GetChildren())
        {
            services.AddSingleton<IToolDescriptor>(new WhatIfPurchaseToolDescriptor(game.Key));
        }

        services.AddScoped<WhatIfPurchaseDays>();
        services.AddScoped<IToolHighlight, WhatIfPurchaseHighlight>();
        services
            .AddOptions<WhatIfPurchaseOptions>()
            .Bind(configuration.GetSection(WhatIfPurchaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}
