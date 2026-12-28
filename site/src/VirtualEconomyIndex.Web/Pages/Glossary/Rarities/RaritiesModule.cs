using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Rarities;

/// <summary>Registers the page of the colours of a Counter-Strike 2 skin.</summary>
public sealed class RaritiesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<RarityPageOptions>()
            .Bind(configuration.GetSection(RarityPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddRarityPriceQuery(configuration);
        services.TryAddScoped<RarityPageBuilder>();
    }
}
