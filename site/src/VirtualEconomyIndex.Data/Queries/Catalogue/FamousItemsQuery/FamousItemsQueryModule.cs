#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Registers <see cref="IFamousItemsQuery"/>.</summary>
public sealed class FamousItemsQueryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddQueryInfrastructure(configuration);
        services.AddOptions<FamousItemsQueryOptions>().Bind(configuration.GetSection(FamousItemsQueryOptions.SectionName));
        services.TryAddScoped<IFamousItemsQuery, FamousItemsQuery>();
    }
}
