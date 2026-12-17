using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.Head;

/// <summary>Registers the <c>&lt;seo-head /&gt;</c> contributors; the tag helper itself is found through <c>@addTagHelper *, VirtualEconomyIndex.Web</c>.</summary>
public sealed class SeoHeadModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSeoHead();
    }
}
