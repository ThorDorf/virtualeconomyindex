using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

public static class PriceHistoryServiceCollectionExtensions
{
    /// <summary>Registers sections 6 and 7 of the item page host (task WEB-021).</summary>
    public static IServiceCollection AddItemsPriceHistory(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemPriceHistoryOptions>()
            .Bind(configuration.GetSection(ItemPriceHistoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, PriceHistorySection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, StatisticsSection>());
        return services;
    }
}
