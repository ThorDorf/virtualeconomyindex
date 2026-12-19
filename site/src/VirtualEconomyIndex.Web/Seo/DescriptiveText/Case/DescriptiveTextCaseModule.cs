using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>Registers the sentence families of the case data summary.</summary>
public sealed class DescriptiveTextCaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddDescriptiveTextCase();
    }
}
