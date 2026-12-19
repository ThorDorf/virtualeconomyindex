namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

public static class ContentShortCodesServiceCollectionExtensions
{
    /// <summary>
    /// Registers the body builder (scoped, because resolvers are scoped) and binds <see cref="ShortCodeOptions"/>.
    /// Resolvers are registered by the tasks that own them.
    /// </summary>
    public static IServiceCollection AddContentShortCodes(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ShortCodeOptions>()
            .Bind(configuration.GetSection(ShortCodeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<IContentBodyBuilder, ContentBodyBuilder>();
        return services;
    }
}
