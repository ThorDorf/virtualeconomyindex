using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>Registers <see cref="CohortReleaseStep"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class CohortReleaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCohortRelease(configuration);
    }
}
