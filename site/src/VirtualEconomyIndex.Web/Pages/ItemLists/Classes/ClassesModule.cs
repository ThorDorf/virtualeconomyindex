using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>Registers the filters of the sticker and agent lists (task WEB-025).</summary>
public sealed class ClassesModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddItemListsClasses(configuration);
    }
}
