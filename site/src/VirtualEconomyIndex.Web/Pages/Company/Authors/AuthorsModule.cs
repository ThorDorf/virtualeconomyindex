using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Company.Authors;

/// <summary>Registers the author pages (<c>/authors/{authorSlug}/</c>); the page itself is found by the Razor Pages route.</summary>
public sealed class AuthorsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddCompanyAuthors(configuration);
    }
}
