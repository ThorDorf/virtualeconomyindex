using VirtualEconomyIndex.Web.Seo.Pipeline;

namespace VirtualEconomyIndex.Web.Seo.Robots;

public static class RobotsServiceCollectionExtensions
{
    public static IServiceCollection AddRobots(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<RobotsOptions>()
            .Bind(configuration.GetSection(RobotsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<RobotsFileWriter>();
        services.AddSingleton<ISeoMiddlewareRegistration, ForcedNoIndexMiddlewareRegistration>();
        return services;
    }
}
