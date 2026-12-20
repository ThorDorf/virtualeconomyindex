using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>Registers the glossary hub and term pages (WEB-042).</summary>
public sealed class TermsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddGlossaryTerms();
    }
}
