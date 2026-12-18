namespace VirtualEconomyIndex.Web.Seo.IndexNow;

public static class IndexNowServiceCollectionExtensions
{
    public static IServiceCollection AddIndexNow(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<IndexNowOptions>()
            .Bind(configuration.GetSection(IndexNowOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHttpClient<IIndexNowClient, IndexNowClient>().AddStandardResilienceHandler();
        return services;
    }
}
