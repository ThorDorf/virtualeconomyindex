using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>Registers the contents and expected value sections of the case page (task WEB-028 step 3).</summary>
public sealed class ContentsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddScoped<ItemChanceFormatter>();
        services.TryAddScoped<PricedCoverageText>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<CasePageContext>, ContentsSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<CasePageContext>, ExpectedValueSection>());
    }
}
