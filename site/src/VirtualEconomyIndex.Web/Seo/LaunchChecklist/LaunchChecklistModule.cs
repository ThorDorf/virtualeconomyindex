using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>Registers the launch checklist command (<c>--seo-launch-check</c>).</summary>
public sealed class LaunchChecklistModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoLaunchChecklist(configuration);
    }
}
