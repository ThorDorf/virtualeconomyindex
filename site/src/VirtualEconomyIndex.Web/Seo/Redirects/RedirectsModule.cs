using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>Registers the redirect table and its middleware.</summary>
public sealed class RedirectsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddRedirects(configuration);
    }
}
