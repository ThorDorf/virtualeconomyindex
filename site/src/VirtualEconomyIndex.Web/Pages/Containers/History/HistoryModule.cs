using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.History;

/// <summary>Registers the price history, data summary and related cases of the case page (task WEB-029 step 6).</summary>
public sealed class HistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<CasePageContext>, CasePriceHistorySection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<CasePageContext>, CaseSummarySection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<CasePageContext>, RelatedCasesSection>());
    }
}
