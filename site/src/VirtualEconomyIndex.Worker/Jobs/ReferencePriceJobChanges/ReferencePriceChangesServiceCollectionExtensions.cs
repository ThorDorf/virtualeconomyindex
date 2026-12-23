using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Pricing.PriceConfirmation;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

public static class ReferencePriceChangesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ReferencePriceChangeStep"/> as a further step of <c>ReferencePriceJob</c> and binds
    /// <c>ReferencePrice:ChangeRefreshMinutes</c>. The step also reads <c>ReferencePrice:MaximumAgeMinutes</c> and
    /// <c>ReferencePrice:BatchSize</c>, bound by <c>AddReferencePriceJob</c>, so both are registered here too.
    /// </summary>
    public static IServiceCollection AddReferencePriceChanges(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ReferencePriceChangesOptions>()
            .Bind(configuration.GetSection(ReferencePriceChangesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<ReferencePriceJobOptions>()
            .Bind(configuration.GetSection(ReferencePriceJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddPriceConfirmation(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IReferencePriceChangeStore, ReferencePriceChangeStore>();
        services.AddScoped<IReferencePriceStep, ReferencePriceChangeStep>();
        return services;
    }
}
