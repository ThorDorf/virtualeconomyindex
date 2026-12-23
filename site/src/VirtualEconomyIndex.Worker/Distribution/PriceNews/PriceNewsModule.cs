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
        services.AddHttpClient(ItemPictureReader.HttpClientName).ConfigureHttpClient(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("VirtualEconomyIndexBot/1.0 (+https://virtualeconomyindex.com/about/)");
        });
        services.TryAddSingleton<IItemPictureReader, ItemPictureReader>();
        services.TryAddScoped<PriceNewsWriter>();
        services.AddBackgroundJob<PriceNewsPostJob>();
    }
}
