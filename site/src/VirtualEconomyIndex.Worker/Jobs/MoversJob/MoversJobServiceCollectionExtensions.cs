using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

public static class MoversJobServiceCollectionExtensions
{
    /// <summary>Registers <see cref="MoversJob"/> and its store and binds <c>Movers</c>. The schedule is <c>Jobs:MoversJob</c>.</summary>
    public static IServiceCollection AddMoversJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<MoversJobOptions>()
            .Bind(configuration.GetSection(MoversJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IMoversStore, MoversStore>();
        services.AddBackgroundJob<MoversJob>();
        return services;
    }
}
