namespace VirtualEconomyIndex.Web.Features.Content.Documents;

public static class ContentDocumentsServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="ContentOptions"/> and registers <see cref="IContentDocumentService"/> (scoped, because the body
    /// builder and the queries it uses are scoped) and the in-memory <c>HybridCache</c> it caches documents in.
    /// </summary>
    public static IServiceCollection AddContentDocuments(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ContentOptions>()
            .Bind(configuration.GetSection(ContentOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHybridCache();
        services.AddScoped<IContentDocumentService, ContentDocumentService>();
        return services;
    }
}
