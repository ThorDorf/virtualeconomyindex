using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>Registers the Markdown renderer.</summary>
public sealed class ContentMarkdownModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentMarkdown();
    }
}
