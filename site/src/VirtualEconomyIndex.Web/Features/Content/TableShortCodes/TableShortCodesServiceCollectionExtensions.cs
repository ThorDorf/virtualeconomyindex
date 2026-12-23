using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

public static class TableShortCodesServiceCollectionExtensions
{
    /// <summary>Binds <see cref="TableShortCodeOptions"/> and registers the resolvers and one source for each table key.</summary>
    public static IServiceCollection AddContentTableShortCodes(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<TableShortCodeOptions>()
            .Bind(configuration.GetSection(TableShortCodeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.AddGameListQuery(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<InlineValueHtml>();
        services.TryAddScoped<CurrentPriceFilter>();
        services.TryAddScoped<TableBlockFactory>();

        services.AddScoped<IShortCodeResolver, TableShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, MarketplaceComparisonShortCodeResolver>();
        services.AddScoped<IShortCodeResolver, PayingMarketplacesShortCodeResolver>();

        services.AddScoped<ITableShortCodeSource, MarketplaceFeesTableSource>();
        services.AddScoped<ITableShortCodeSource, MarketplacePriceLevelsTableSource>();
        services.AddScoped<ITableShortCodeSource, CaseReturnsTableSource>();
        services.AddScoped<ITableShortCodeSource, CasePricesTableSource>();
        services.AddScoped<ITableShortCodeSource, MoversTableSource>();
        services.TryAddScoped<SinceUpdateTableSource>();
        services.AddScoped<ITableShortCodeSource>(provider => provider.GetRequiredService<SinceUpdateTableSource>());
        services.AddScoped<ITableShortCodeSource, IndexConstituentsTableSource>();
        services.AddScoped<ITableShortCodeSource, VariantPricesTableSource>();
        services.AddScoped<ITableShortCodeSource, DataSourcesTableSource>();
        services.AddScoped<ITableShortCodeSource, GameSourcesTableSource>();
        services.AddScoped<ITableShortCodeSource, CheapestTableSource>();
        services.AddScoped<ITableShortCodeSource, MostExpensiveTableSource>();
        services.AddScoped<ITableShortCodeSource, MostExpensiveNamedTableSource>();
        services.AddScoped<ITableShortCodeSource, StatTrakPremiumTableSource>();
        services.AddScoped<ITableShortCodeSource, StatTrakPremiumByPriceTableSource>();
        services.AddScoped<ITableShortCodeSource, TrainingCostsTableSource>();
        services.AddScoped<ITableShortCodeSource, SkillCostsTableSource>();
        services.AddScoped<HighAlchemyRanking>();
        services.AddScoped<ITableShortCodeSource, HighAlchemyTableSource>();
        return services;
    }
}
