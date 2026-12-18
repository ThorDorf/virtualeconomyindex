namespace VirtualEconomyIndex.Web.Seo.StructuredData.Dataset;

public static class StructuredDataDatasetServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataDataset(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IDatasetNodeBuilder, DatasetNodeBuilder>();
        return services;
    }
}
