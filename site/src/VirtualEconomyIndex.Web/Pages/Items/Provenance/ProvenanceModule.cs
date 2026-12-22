using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>Registers the wear range, "Contained in", index membership and tools sections of the item page (task WEB-022 step 5).</summary>
public sealed class ProvenanceModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ItemsProvenanceOptions>()
            .Bind(configuration.GetSection(ItemsProvenanceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddScoped<ItemChanceFormatter>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, WearRangeSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, ContainedInSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, IndexMembershipSection>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IPageSection<ItemPageContext>, ItemToolsSection>());
    }
}
