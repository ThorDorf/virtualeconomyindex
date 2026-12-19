using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob;

/// <summary>Registers <see cref="SearchDocumentRefreshJob"/>; found by assembly scanning.</summary>
public sealed class SearchDocumentRefreshJobModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSearchDocumentRefreshJob(configuration);
    }
}
