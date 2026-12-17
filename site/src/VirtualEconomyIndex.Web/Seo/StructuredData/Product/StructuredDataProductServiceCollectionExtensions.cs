namespace VirtualEconomyIndex.Web.Seo.StructuredData.Product;

public static class StructuredDataProductServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataProduct(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ProductMarkupOptions>()
            .Bind(configuration.GetSection(ProductMarkupOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IProductNodeBuilder, ProductNodeBuilder>();
        return services;
    }
}
