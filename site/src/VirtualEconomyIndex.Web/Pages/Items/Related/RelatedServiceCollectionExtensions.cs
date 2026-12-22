using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

public static class RelatedServiceCollectionExtensions
{
    /// <summary>Registers the sections that lead from an item page to other items (task WEB-023).</summary>
    public static IServiceCollection AddItemsRelated(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, RelatedItemsSection>());
        return services;
    }
}
