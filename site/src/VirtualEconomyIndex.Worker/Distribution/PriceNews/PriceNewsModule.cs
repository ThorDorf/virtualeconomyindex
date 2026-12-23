using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Registers the price posts; found by assembly scanning. The host supplies the <c>IPriceTextFormatter</c>.</summary>
public sealed class PriceNewsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services
            .AddOptions<PriceNewsOptions>()
            .Bind(configuration.GetSection(PriceNewsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<IPriceMoveReader, PriceMoveReader>();
        services.TryAddScoped<ISingleItemLog, SingleItemLog>();
        services.TryAddScoped<IKnownItemReader, KnownItemReader>();
        services.TryAddSingleton<IDrawingStore, DrawingStore>();
        services.TryAddSingleton<DrawingChooser>();
        services.TryAddScoped<PriceNewsWriter>();
        services.AddBackgroundJob<PriceNewsPostJob>();
    }
}
