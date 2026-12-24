using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.MagicCardDetails;

/// <summary>Registers the card details section of the item page (task EXP-044).</summary>
public sealed class MagicCardDetailsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, MagicCardDetailsSection>());
}
