using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>Registers the shared page support of task WEB-007.</summary>
public sealed class PageSupportModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPageSupport();
    }
}
