using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

/// <summary>Registers the internal link module builder and the glossary link planner.</summary>
public sealed class LinkModulesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoLinkModules(configuration);
    }
}
