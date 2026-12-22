using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;

/// <summary>Registers <see cref="IndexNowSubmissionJob"/>; found by assembly scanning.</summary>
public sealed class IndexNowSubmissionJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexNowSubmissionJob(configuration);
    }
}
