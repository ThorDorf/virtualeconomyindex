using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.WarframeSet;

/// <summary>Registers the comparison of a Warframe set with its parts (task EXP-035).</summary>
public sealed class WarframeSetModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, WarframeSetSection>());
    }
}
