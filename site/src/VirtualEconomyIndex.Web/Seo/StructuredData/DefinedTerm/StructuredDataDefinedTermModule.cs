using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.StructuredData.DefinedTerm;

/// <summary>Registers the builder of the <c>DefinedTerm</c> nodes of glossary term pages.</summary>
public sealed class StructuredDataDefinedTermModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddStructuredDataDefinedTerm(configuration);
    }
}
