using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>The real job runner services (MySQL lock, recorder and state store) on one test database, with the given jobs.</summary>
public sealed class DatabaseJobRunnerHarness : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly StoppingApplicationLifetime lifetime = new();

    public DatabaseJobRunnerHarness(string connectionString, IReadOnlyList<IBackgroundJob> jobs)
    {
        var values = new Dictionary<string, string?>
        {
            [DatabaseConnectionString.ConfigurationKey] = connectionString,
            ["Jobs:Enabled"] = "true",
            ["Jobs:StepBudgetSeconds"] = "45",
            ["Jobs:MinimumStepSeconds"] = "10",
            ["Jobs:AbandonedStepGraceSeconds"] = "120",
        };
        foreach (var job in jobs)
        {
            values[$"Jobs:{job.Name}:IntervalSeconds"] = "60";
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(Logs));
        services.AddSingleton<IHostApplicationLifetime>(lifetime);
        services.AddDatabase(configuration);
        services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource(jobs));
        services.AddScheduling(configuration);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    public CapturingLoggerProvider Logs { get; } = new();

    public JobRunner Runner => provider.GetRequiredService<JobRunner>();

    public IJobRunLock Lock => provider.GetRequiredService<IJobRunLock>();

    public async ValueTask DisposeAsync()
    {
        await provider.DisposeAsync();
        lifetime.Dispose();
        Logs.Dispose();
    }
}
