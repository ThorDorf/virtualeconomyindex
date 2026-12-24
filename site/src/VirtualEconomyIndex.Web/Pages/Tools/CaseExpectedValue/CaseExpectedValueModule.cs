using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

public sealed class CaseExpectedValueModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<IToolDescriptor, CaseExpectedValueToolDescriptor>();
        services.AddScoped<IToolHighlight, CaseExpectedValueHighlight>();
    }
}
