using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// Registers the resolvers of the inline value codes. This type is also the marker of the resource file
/// <c>Resources/Features/Content/InlineShortCodes/InlineShortCodesModule.resx</c>.
/// </summary>
public sealed class InlineShortCodesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddContentInlineShortCodes(configuration);
    }
}
