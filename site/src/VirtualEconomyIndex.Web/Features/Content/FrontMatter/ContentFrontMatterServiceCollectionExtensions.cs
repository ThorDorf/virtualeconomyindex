namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

public static class ContentFrontMatterServiceCollectionExtensions
{
    public static IServiceCollection AddContentFrontMatter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ContentFrontMatterOptions>()
            .Bind(configuration.GetSection(ContentFrontMatterOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IContentFileParser, ContentFileParser>();
        services.AddSingleton<IContentFrontMatterValidator, ContentFrontMatterValidator>();
        return services;
    }
}
