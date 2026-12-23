using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.MagicPrintings;

/// <summary>Registers the row of printings of a Magic card.</summary>
public sealed class MagicPrintingsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, MagicPrintingsSection>());
}
