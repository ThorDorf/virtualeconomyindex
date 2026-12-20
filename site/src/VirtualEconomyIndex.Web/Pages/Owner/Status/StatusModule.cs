using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>Registers the owner status page (WEB-058).</summary>
public sealed class StatusModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOwnerStatus(configuration);
    }
}
