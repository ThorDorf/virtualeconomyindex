using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>The defaults every host of the site starts with: time, logging and module discovery.</summary>
public static class HostDefaults
{
    /// <summary>Categories logged at <see cref="LogLevel.Warning"/> and above only.</summary>
    public static IReadOnlyList<string> QuietCategories { get; } = ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore"];

    /// <summary>
    /// Registers <see cref="TimeProvider.System"/>; clears the logging providers and adds the simple console in
    /// <c>Development</c> and the <c>application_log</c> provider (<see cref="ApplicationLogLoggerProvider"/>) in every
    /// other environment, because shared hosting has no console to read (decision HOST-7); logs
    /// <see cref="QuietCategories"/> at <see cref="LogLevel.Warning"/> and above; then calls
    /// <see cref="ModuleDiscovery.AddVirtualEconomyIndexModules(IHostApplicationBuilder)"/>.
    /// </summary>
    public static IHostApplicationBuilder AddVirtualEconomyIndexHostDefaults(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services
            .AddOptions<ApplicationLogLoggerOptions>()
            .Bind(builder.Configuration.GetSection(ApplicationLogLoggerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.TryAddSingleton<ApplicationLogStatistics>();
        builder.Services.TryAddSingleton<IApplicationLogStatistics>(services => services.GetRequiredService<ApplicationLogStatistics>());
        builder.Services.TryAddSingleton<IApplicationLogWriter, MySqlApplicationLogWriter>();

        builder.Logging.ClearProviders();
        if (builder.Environment.IsDevelopment())
        {
            builder.Logging.AddSimpleConsole();
        }
        else
        {
            builder.Services.TryAddSingleton<ApplicationLogLoggerProvider>();
            builder.Services.AddSingleton<ILoggerProvider>(services => services.GetRequiredService<ApplicationLogLoggerProvider>());
        }

        foreach (var category in QuietCategories)
        {
            builder.Logging.AddFilter(category, LogLevel.Warning);
        }

        builder.AddVirtualEconomyIndexModules();
        return builder;
    }
}
