using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

public static class ItemObjectJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ItemObjectJob"/> and its options.</summary>
    public static IServiceCollection AddItemObjectJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemObjectJobOptions>()
            .Bind(configuration.GetSection(ItemObjectJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddBackgroundJob<ItemObjectJob>();
        return services;
    }
}
