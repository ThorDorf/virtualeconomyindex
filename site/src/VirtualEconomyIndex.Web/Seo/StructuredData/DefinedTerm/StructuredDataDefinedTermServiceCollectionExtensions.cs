namespace VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

public static class StructuredDataDefinedTermServiceCollectionExtensions
{
    public static IServiceCollection AddStructuredDataDefinedTerm(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton<IDefinedTermNodeBuilder, DefinedTermNodeBuilder>();
        return services;
    }
}
