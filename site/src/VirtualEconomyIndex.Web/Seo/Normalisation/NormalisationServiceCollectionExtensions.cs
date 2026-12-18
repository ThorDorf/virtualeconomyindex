using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Normalisation;

public static class NormalisationServiceCollectionExtensions
{
    public static IServiceCollection AddUrlNormalisation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ICanonicalPathResolver, CanonicalPathResolver>();
        services.AddSingleton<ISeoMiddlewareRegistration, CanonicalPathMiddlewareRegistration>();
        return services;
    }
}
