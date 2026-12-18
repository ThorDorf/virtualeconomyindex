using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>Registers the content file parser and the front matter validator.</summary>
public sealed class ContentFrontMatterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentFrontMatter(configuration);
    }
}
