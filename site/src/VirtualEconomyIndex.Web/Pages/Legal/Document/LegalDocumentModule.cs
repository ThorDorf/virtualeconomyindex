using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>Registers the legal documents (WEB-009).</summary>
public sealed class LegalDocumentModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddLegalDocument(configuration);
    }
}
