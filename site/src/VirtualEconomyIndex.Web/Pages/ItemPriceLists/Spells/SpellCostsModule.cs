using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>Registers the cost of an hour of casting and the job that collects its prices; found by assembly scanning.</summary>
public sealed class SpellCostsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<SpellCostOptions>()
            .Bind(configuration.GetSection(SpellCostOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton<RuneMonthsStore>();
        services.TryAddScoped<SpellCostsBuilder>();
        services.AddBackgroundJob<SpellRunePriceJob>();
    }
}
