using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Running;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

/// <summary>
/// The one Web host with the job runner on in-memory stores, <c>Owner:Key</c> = <see cref="OwnerKey"/>,
/// <c>Jobs:Enabled</c> true and only the given jobs (real jobs registered by modules are removed; each with <c>IntervalSeconds</c> 60 unless <c>configureSchedules</c> is false).
/// </summary>
public sealed class JobRunWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string OwnerKey = "test-owner-key";

    private readonly string keysDirectory = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-tests-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string?> settings;
    private readonly IReadOnlyList<IBackgroundJob> jobs;

    public JobRunWebApplicationFactory(
        IReadOnlyList<IBackgroundJob> jobs,
        IReadOnlyDictionary<string, string?>? additionalSettings = null,
        bool configureSchedules = true)
    {
        this.jobs = jobs;
        Recorder = new InMemoryJobRunRecorder(TimeProvider.System);
        settings = new Dictionary<string, string?>
        {
            [DatabaseConnectionString.ConfigurationKey] = BuildClosedPortConnectionString(),
            ["Database:MigrateAtStart"] = "false",
            ["DataProtection:KeysDirectory"] = keysDirectory,
            ["Owner:Key"] = OwnerKey,
            ["Jobs:Enabled"] = "true",
        };

        if (configureSchedules)
        {
            foreach (var job in jobs)
            {
                settings[$"Jobs:{job.Name}:IntervalSeconds"] = "60";
            }
        }

        foreach (var setting in additionalSettings ?? new Dictionary<string, string?>())
        {
            settings[setting.Key] = setting.Value;
        }
    }

    public InMemoryJobRunLock Lock { get; } = new();

    public InMemoryJobRunRecorder Recorder { get; }

    public InMemoryJobStateStore Store { get; } = new();

    public static string BuildClosedPortConnectionString()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return $"Server=127.0.0.1;Port={port};Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only";
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(settings));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IJobRunLock>(Lock);
            services.AddSingleton<IJobRunRecorder>(Recorder);
            services.AddSingleton<IJobStateStore>(Store);

            // Only the scripted jobs run: the real jobs that modules register are removed, so a new job never changes these tests.
            services.RemoveAll<IBackgroundJob>();
            services.RemoveAll<IBackgroundJobSource>();
            services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource(jobs));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(keysDirectory))
        {
            Directory.Delete(keysDirectory, recursive: true);
        }
    }
}
