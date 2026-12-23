using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

public static class ClassesServiceCollectionExtensions
{
    public static IServiceCollection AddItemListsClasses(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ClassListOptions>()
            .Bind(configuration.GetSection(ClassListOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, TournamentFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, TeamFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, FinishFilterDefinition>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IItemListFilterDefinition, FactionFilterDefinition>());
        return services;
    }
}
