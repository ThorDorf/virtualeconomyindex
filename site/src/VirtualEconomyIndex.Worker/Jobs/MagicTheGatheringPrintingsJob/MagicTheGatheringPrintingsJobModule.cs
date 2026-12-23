using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

/// <summary>Registers <see cref="MagicTheGatheringPrintingsJob"/> and the store the card pages read; found by assembly scanning.</summary>
public sealed class MagicTheGatheringPrintingsJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<MagicTheGatheringPrintingsOptions>()
            .Bind(configuration.GetSection(MagicTheGatheringPrintingsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<MagicTheGatheringPrintingStore>();
        services.TryAddScoped<PilotCardListStore>();
        services.AddBackgroundJob<MagicTheGatheringPrintingsJob>();
    }
}
