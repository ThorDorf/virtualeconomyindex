using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Domain.Indexes;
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
            .Validate(options => options.Windows.All(MoversWindowKeys.IsValid), "Movers:Windows may hold only 24-hours, 7-days and 30-days.")
            .Validate(
                options => options.Games.Values
                    .SelectMany(game => new object?[] { game, game.SteadyPrices }.OfType<object>())
                    .All(section => Validator.TryValidateObject(section, new ValidationContext(section), null, validateAllProperties: true)),
                "A game of Movers:Games has a filter outside its range.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IMoversStore, MoversStore>();
        services.AddBackgroundJob<MoversJob>();
        return services;
    }
}
