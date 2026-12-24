using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.SheepShearing;

/// <summary>Registers the sheep shearing game: its texts and its two addresses in the sitemap.</summary>
public sealed class SheepShearingModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, SheepShearingSitemapPathSource>());
    }
}
