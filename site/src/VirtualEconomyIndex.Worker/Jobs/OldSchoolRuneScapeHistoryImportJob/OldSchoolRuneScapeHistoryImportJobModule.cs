using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.OldSchoolRuneScapeHistoryImportJob;

/// <summary>Registers <see cref="OldSchoolRuneScapeHistoryImportJob"/>; found by assembly scanning.</summary>
public sealed class OldSchoolRuneScapeHistoryImportJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOldSchoolRuneScapeHistoryImportJob(configuration);
    }
}
