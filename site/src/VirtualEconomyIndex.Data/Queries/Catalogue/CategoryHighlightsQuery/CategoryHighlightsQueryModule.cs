using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Registers <see cref="ICategoryHighlightsQuery"/> (scoped) and the query infrastructure it uses.</summary>
public sealed class CategoryHighlightsQueryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddQueryInfrastructure(configuration);
        services.TryAddScoped<ICategoryHighlightsQuery, CategoryHighlightsQuery>();
    }
}
