using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Head;

public static class SeoHeadServiceCollectionExtensions
{
    public static IServiceCollection AddSeoHead(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<RobotsDirectiveResolver>();
        services.AddSingleton<ISeoHeadContributor, CoreHeadContributor>();
        return services;
    }
}
