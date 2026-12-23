using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>Registers the bot; found by assembly scanning.</summary>
public sealed class TelegramBotModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services
            .AddOptions<TelegramBotOptions>()
            .Bind(configuration.GetSection(TelegramBotOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // The address of every call holds the token, so nothing about these calls is logged.
        services.AddHttpClient(TelegramRegistrationJob.HttpClientName).RemoveAllLoggers();
        services.TryAddSingleton<TelegramRequestLimiter>();
        services.TryAddScoped<TelegramUpdateHandler>();
        services.AddBackgroundJob<TelegramRegistrationJob>();
    }
}
