using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

public static class ItemPriceListServiceCollectionExtensions
{
    public static IServiceCollection AddItemPriceLists(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services
            .AddOptions<ItemPriceListOptions>()
            .Bind(configuration.GetSection(ItemPriceListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<ItemPriceListReader>();
        services.TryAddScoped<ItemPriceListViewBuilder>();
        services.TryAddScoped<ItemPriceListShowroomBuilder>();
        services.TryAddScoped<ItemPriceListMethodComparer>();
        services.TryAddScoped<ExchangeBoardBuilder>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, ExchangeBoardSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<GameHubContext>, PriceListCardsSection>());
        services.TryAddScoped<ItemPriceListMethodComparisonBuilder>();
        services.TryAddScoped<ItemPriceListRecipeComparisonBuilder>();
        services.TryAddScoped<ItemPriceListMethodComparer>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, ItemPriceListSitemapPathSource>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, ItemPriceListNavigationEntryProvider>());
        return services;
    }
}
