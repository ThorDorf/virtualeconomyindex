using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Wears;

/// <summary>Registers the pages of the five wears of a Counter-Strike 2 skin.</summary>
public sealed class WearsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<WearPageOptions>()
            .Bind(configuration.GetSection(WearPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddWearPriceQuery(configuration);
        services.TryAddScoped<WearPageBuilder>();
    }
}
