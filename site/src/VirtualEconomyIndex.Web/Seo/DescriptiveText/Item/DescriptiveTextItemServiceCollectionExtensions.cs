using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

public static class DescriptiveTextItemServiceCollectionExtensions
{
    public static IServiceCollection AddDescriptiveTextItem(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemSummaryOptions>()
            .Bind(configuration.GetSection(ItemSummaryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();

        AddFamily<TrendFamily>(services);
        AddFamily<FlatTrendFamily>(services);
        AddFamily<CheapestMarketplaceFamily>(services);
        AddFamily<PositionInCollectionFamily>(services);
        AddFamily<LiquidityFamily>(services);
        AddFamily<HistoryRangeFamily>(services);
        return services;
    }

    private static void AddFamily<TFamily>(IServiceCollection services)
        where TFamily : class, ISentenceFamily<ItemSummaryFacts>
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISentenceFamily<ItemSummaryFacts>, TFamily>());
    }
}
