using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Components.RelatedArticles;

public sealed class RelatedArticlesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) =>
        services.AddOptions<RelatedArticlesOptions>().Bind(configuration.GetSection(RelatedArticlesOptions.SectionName));
}
