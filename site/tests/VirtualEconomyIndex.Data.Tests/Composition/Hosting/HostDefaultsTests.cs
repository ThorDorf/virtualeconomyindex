using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Composition.Hosting;
using SiteHostDefaults = VirtualEconomyIndex.Data.Composition.Hosting.HostDefaults;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>Which logging provider each environment gets, and the rest of the host defaults (decision HOST-7).</summary>
public sealed class HostDefaultsTests
{
    [Fact]
    public void Development_logs_to_the_console_only()
    {
        using var host = BuildHost(Environments.Development);

        var providers = host.Services.GetServices<ILoggerProvider>().ToList();

        Assert.Contains(providers, provider => provider is ConsoleLoggerProvider);
        Assert.DoesNotContain(providers, provider => provider is ApplicationLogLoggerProvider);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Every_other_environment_logs_to_application_log_only(string environmentName)
    {
        using var host = BuildHost(environmentName);

        var provider = Assert.Single(host.Services.GetServices<ILoggerProvider>());

        Assert.IsType<ApplicationLogLoggerProvider>(provider);
        Assert.Equal(LogLevel.Warning, ((ApplicationLogLoggerProvider)provider).MinimumLevel);
    }

    [Fact]
    public void Framework_categories_log_warnings_and_above_only()
    {
        using var host = BuildHost(Environments.Development);
        var loggerFactory = host.Services.GetRequiredService<ILoggerFactory>();

        foreach (var category in SiteHostDefaults.QuietCategories)
        {
            var logger = loggerFactory.CreateLogger(category + ".Probe");
            Assert.False(logger.IsEnabled(LogLevel.Information));
            Assert.True(logger.IsEnabled(LogLevel.Warning));
        }
    }

    [Fact]
    public void Time_statistics_and_module_discovery_are_registered()
    {
        using var host = BuildHost(Environments.Development);

        Assert.Same(TimeProvider.System, host.Services.GetRequiredService<TimeProvider>());
        var statistics = host.Services.GetRequiredService<IApplicationLogStatistics>();
        Assert.Equal(0, statistics.DroppedEntryCount);
        Assert.NotNull(host.Services.GetRequiredService<ModuleCatalogue>());
    }

    private static IHost BuildHost(string environmentName)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = environmentName,
            DisableDefaults = true,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:VirtualEconomyIndex"] = "Server=127.0.0.1;Port=1;Database=probe;User ID=probe;Password=probe",
        });
        builder.AddVirtualEconomyIndexHostDefaults();
        return builder.Build();
    }
}
