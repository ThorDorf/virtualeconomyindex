using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Pricing.PriceConfirmation;

/// <summary>Registers the <see cref="PriceConfirmationRule"/> of the configuration.</summary>
public sealed class PriceConfirmationModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) => services.AddPriceConfirmation(configuration);
}

public static class PriceConfirmationServiceCollectionExtensions
{
    public static IServiceCollection AddPriceConfirmation(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<PriceConfirmationOptions>()
            .Bind(configuration.GetSection(PriceConfirmationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddSingleton(provider => provider.GetRequiredService<IOptions<PriceConfirmationOptions>>().Value.ToRule());
        return services;
    }
}
