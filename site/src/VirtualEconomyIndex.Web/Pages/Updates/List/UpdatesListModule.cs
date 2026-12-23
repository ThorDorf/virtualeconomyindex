using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>Registers the update list (task WEB-033).</summary>
public sealed class UpdatesListModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddUpdatesList(configuration);
    }
}
