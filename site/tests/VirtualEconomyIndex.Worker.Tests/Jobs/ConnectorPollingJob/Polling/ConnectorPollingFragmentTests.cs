using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// The shipped configuration fragments: every connector module of the Ingestion project gives one polling job, and one per further game, and every
/// job name has a valid <c>Jobs:ConnectorPollingJob:&lt;ConnectorName&gt;</c> section.
/// </summary>
public sealed class ConnectorPollingFragmentTests
{
    private const string ConnectorNamespacePrefix = "VirtualEconomyIndex.Ingestion.Connectors.";

    private static readonly string[] ConnectorsOfSeveralGames = ["MarketCsgo", "Skinport", "Waxpeer"];

    private static readonly string[] FurtherGames = ["dota2", "rust", "tf2"];

    [Fact]
    public async Task Every_registered_connector_gives_one_job_whose_schedule_section_is_in_the_shipped_fragments()
    {
        var configuration = LoadShippedFragments();
        var services = OfflineServices.Create(configuration, new RecordingHealthRecorder(), new RecordingObservationChangeWriter(), new EmptyVariantMatcher());
        var environment = new HostingEnvironment { EnvironmentName = Environments.Production };
        var connectorModules = typeof(IMarketplaceConnector).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false }
                && typeof(IFeatureModule).IsAssignableFrom(type)
                && type.Namespace?.StartsWith(ConnectorNamespacePrefix, StringComparison.Ordinal) == true)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();
        foreach (var moduleType in connectorModules)
        {
            ((IFeatureModule)Activator.CreateInstance(moduleType)!).Register(services, configuration, environment);
        }

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var connectorNames = scope.ServiceProvider.GetServices<IMarketplaceConnector>().Select(connector => connector.ConnectorName).ToList();
        var jobs = scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs().ToList();

        Assert.NotEmpty(connectorNames);
        Assert.Equal(ExpectedConnectorNames().Order(StringComparer.Ordinal), connectorNames.Order(StringComparer.Ordinal));
        Assert.Equal(
            connectorNames
                .Concat(ConnectorsOfSeveralGames.SelectMany(name => FurtherGames.Select(game => name + ":" + game)))
                .Select(name => JobScheduleReader.ConnectorPollingJobNamePrefix + name).Order(StringComparer.Ordinal),
            jobs.Select(job => job.Name).Order(StringComparer.Ordinal));
        Assert.Equal(jobs.Count, jobs.Select(job => job.Name).Distinct(StringComparer.Ordinal).Count());
        foreach (var job in jobs)
        {
            Assert.True(configuration.GetSection($"Jobs:{job.Name}").Exists(), $"Jobs:{job.Name} is missing from the shipped fragments.");
            var schedule = JobScheduleReader.Read(configuration, job.Name);
            Assert.NotNull(schedule.IntervalSeconds);
        }
    }

    [Fact]
    public void The_fragment_binds_the_polling_options()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ConnectorPollingJob.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        var services = new ServiceCollection();
        services.AddConnectorPollingJob(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<ConnectorPollingOptions>>().Value;

        Assert.Equal("cs2", options.DefaultGameSlug);
        Assert.Equal(20, options.UnmatchedNamesLogged);
    }

    [Fact]
    public void An_empty_game_slug_fails_validation()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectorPolling:DefaultGameSlug"] = string.Empty })
            .Build();
        var services = new ServiceCollection();
        services.AddConnectorPollingJob(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<ConnectorPollingOptions>>().Value);
    }

    private static IConfiguration LoadShippedFragments()
    {
        var builder = new ConfigurationBuilder();
        foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Configuration"), "*.json").Order(StringComparer.Ordinal))
        {
            builder.AddJsonFile(path, optional: false);
        }

        return builder.Build();
    }

    /// <summary>The connector names of every connector class in the Ingestion project.</summary>
    private static IEnumerable<string> ExpectedConnectorNames()
    {
        return typeof(IMarketplaceConnector).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false }
                && typeof(IMarketplaceConnector).IsAssignableFrom(type)
                && typeof(INamedConnector).IsAssignableFrom(type))
            .Select(type => (string)type.GetProperty(nameof(INamedConnector.StaticConnectorName), BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!);
    }
}
