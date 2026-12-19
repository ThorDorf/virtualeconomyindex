using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>Registers the content document service.</summary>
public sealed class ContentDocumentsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentDocuments(configuration);
    }
}
