using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

public static class DescriptiveTextCaseServiceCollectionExtensions
{
    public static IServiceCollection AddDescriptiveTextCase(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();

        AddFamily<ExpectedValueFamily>(services);
        AddFamily<ActiveSupplyFamily>(services);
        AddFamily<RetiredSupplyFamily>(services);
        AddFamily<ValueConcentrationFamily>(services);
        AddFamily<CaseTrendFamily>(services);
        AddFamily<CaseCheapestMarketplaceFamily>(services);
        return services;
    }

    private static void AddFamily<TFamily>(IServiceCollection services)
        where TFamily : class, ISentenceFamily<CaseSummaryFacts>
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISentenceFamily<CaseSummaryFacts>, TFamily>());
    }
}
