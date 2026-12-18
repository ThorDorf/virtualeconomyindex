using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>Registers <see cref="DataRetentionJob"/> and its rules (decision REPO-3).</summary>
public sealed class DataRetentionJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDataRetentionJob(configuration);
    }
}
