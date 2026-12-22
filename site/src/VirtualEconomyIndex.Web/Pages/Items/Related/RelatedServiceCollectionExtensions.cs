using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

public static class RelatedServiceCollectionExtensions
{
    /// <summary>Registers the sections that lead from an item page to other items (task WEB-023).</summary>
    public static IServiceCollection AddItemsRelated(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemsRelatedOptions>()
            .Bind(configuration.GetSection(ItemsRelatedOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, RelatedItemsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, DataSummarySection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, MethodologyLinksSection>());
        return services;
    }
}
