using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

/// <summary>Registers the canonical path builder for pages with query parameters.</summary>
public sealed class QueryParametersModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoQueryParameters(configuration);
    }
}
