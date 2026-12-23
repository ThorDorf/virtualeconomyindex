using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Pages.Support;

public static class PageSupportServiceCollectionExtensions
{
    /// <summary>Registers the open generic section host <see cref="PageSectionLoader{TContext}"/> as a scoped service.</summary>
    public static IServiceCollection AddPageSupport(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization();
        services.AddOptions<PlacePictureOptions>().BindConfiguration(PlacePictureOptions.SectionName);
        services.TryAddScoped(typeof(IPageSectionLoader<>), typeof(PageSectionLoader<>));
        return services;
    }
}
