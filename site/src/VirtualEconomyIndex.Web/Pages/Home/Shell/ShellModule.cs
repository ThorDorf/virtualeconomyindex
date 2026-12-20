using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>Registers the home page shell (WEB-008).</summary>
public sealed class ShellModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddHomeShell(configuration);
    }
}
