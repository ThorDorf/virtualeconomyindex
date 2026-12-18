using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.OpenGraph;

public static class OpenGraphServiceCollectionExtensions
{
    public static IServiceCollection AddOpenGraph(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddSingleton<ISeoHeadContributor, OpenGraphHeadContributor>();
        return services;
    }
}
