using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.Core;

public static class StructuredDataCoreServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataCore(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<StructuredDataIdentifiers>();
        services.AddSingleton<IWebPageNodeBuilder, WebPageNodeBuilder>();
        services.AddSingleton<BreadcrumbListNodeBuilder>();
        services.AddSingleton<ISeoHeadContributor, JsonLdGraphContributor>();
        return services;
    }
}
