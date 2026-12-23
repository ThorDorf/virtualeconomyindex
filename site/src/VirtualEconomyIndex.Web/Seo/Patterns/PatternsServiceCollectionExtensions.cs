namespace VirtualEconomyIndex.Web.Seo.Patterns;

public static class PatternsServiceCollectionExtensions
{
    public static IServiceCollection AddSeoPatterns(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLocalization();
        services.AddSingleton<LeagueNames>();
        services.AddSingleton<IPagePatternBuilder, PagePatternBuilder>();
        services.AddSingleton<IImageAlternativeTextBuilder, ImageAlternativeTextBuilder>();
        return services;
    }
}
