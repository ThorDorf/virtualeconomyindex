using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>Registers the bot and its commands; found by assembly scanning.</summary>
public sealed class DiscordBotModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services
            .AddOptions<DiscordBotOptions>()
            .Bind(configuration.GetSection(DiscordBotOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddHttpClient(DiscordCommandRegistrationJob.HttpClientName).ConfigureHttpClient(client =>
        {
            client.BaseAddress = new Uri("https://discord.com/api/v10/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("DiscordBot (https://virtualeconomyindex.com, 1.0)");
        });
        services.TryAddSingleton<DiscordCommandLimiter>();
        services.TryAddScoped<IDiscordInstallationLog, DiscordInstallationLog>();
        services.TryAddScoped<DiscordInteractionHandler>();
        services.TryAddScoped<IPricedItemFinder, PricedItemFinder>();
        services.TryAddScoped<ItemPriceReader>();
        services.AddScoped<IDiscordSlashCommand, PriceSlashCommand>();
        services.AddBackgroundJob<DiscordCommandRegistrationJob>();
    }
}
