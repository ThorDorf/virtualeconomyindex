using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>
/// Registers <see cref="IEditorialShowcaseBuilder"/>. This type is also the marker of the resource file
/// <c>Resources/Pages/EditorialSupport/Showcase/EditorialShowcaseModule.resx</c>.
/// </summary>
public sealed class EditorialShowcaseModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<EditorialShowcaseOptions>().Bind(configuration.GetSection(EditorialShowcaseOptions.SectionName));
        services.AddScoped<IEditorialShowcaseBuilder, EditorialShowcaseBuilder>();
    }
}
