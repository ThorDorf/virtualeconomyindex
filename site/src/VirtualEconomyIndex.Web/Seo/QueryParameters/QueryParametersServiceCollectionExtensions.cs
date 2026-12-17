namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

public static class QueryParametersServiceCollectionExtensions
{
    public static IServiceCollection AddSeoQueryParameters(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<ICanonicalPathBuilder, CanonicalPathBuilder>();
        return services;
    }
}
