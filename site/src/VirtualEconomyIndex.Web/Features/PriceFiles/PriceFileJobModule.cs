using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.PriceFiles;

/// <summary>Registers <see cref="PriceFileJob"/>, only while the data interface is switched on.</summary>
public sealed class PriceFileJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.GetValue<bool>(ApiOptions.EnabledKey))
        {
            services.AddBackgroundJob<PriceFileJob>();
        }
    }
}
