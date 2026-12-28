using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary>Registers <see cref="PriceDayRecoveryJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class PriceDayRecoveryJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<PriceDayRecoveryJobOptions>()
            .Bind(configuration.GetSection(PriceDayRecoveryJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddReferencePriceJob(configuration);
        services.AddDailyRollupJob(configuration);
        services.AddScoped<IPriceDayRecoveryStore, PriceDayRecoveryStore>();
        services.AddBackgroundJob<PriceDayRecoveryJob>();
    }
}
