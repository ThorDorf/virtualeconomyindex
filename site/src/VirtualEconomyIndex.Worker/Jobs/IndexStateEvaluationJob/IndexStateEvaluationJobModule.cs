using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>Registers <see cref="IndexStateEvaluationJob"/>; the host discovers it by assembly scanning (REPO-3).</summary>
public sealed class IndexStateEvaluationJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddIndexStateEvaluationJob(configuration);
    }
}
