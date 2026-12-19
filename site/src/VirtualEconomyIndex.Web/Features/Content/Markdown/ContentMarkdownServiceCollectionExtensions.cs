namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

public static class ContentMarkdownServiceCollectionExtensions
{
    public static IServiceCollection AddContentMarkdown(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IMarkdownRenderer, MarkdownRenderer>();
        return services;
    }
}
