using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition.Jobs;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>
/// A <see cref="JobRunner"/> on in-memory stores, a <see cref="FakeTimeProvider"/> and the given jobs. Every job gets
/// <c>Jobs:&lt;Name&gt;:IntervalSeconds</c> = 60 unless the settings give it a schedule.
/// </summary>
public sealed class JobRunnerHarness : IAsyncDisposable
{
    public static readonly DateTimeOffset StartTime = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider provider;
    private readonly StoppingApplicationLifetime lifetime = new();

    public JobRunnerHarness(
        IReadOnlyList<IBackgroundJob> jobs,
        IReadOnlyDictionary<string, string?>? settings = null,
        IReadOnlyList<IJobStepCompletedHandler>? handlers = null)
    {
        TimeProvider = new FakeTimeProvider(StartTime);
        Recorder = new InMemoryJobRunRecorder(TimeProvider);

        var values = new Dictionary<string, string?>
        {
            ["Jobs:Enabled"] = "true",
            ["Jobs:StepBudgetSeconds"] = "45",
            ["Jobs:MinimumStepSeconds"] = "10",
            ["Jobs:AbandonedStepGraceSeconds"] = "120",
            ["Jobs:CallIntervalSeconds"] = "300",
            ["Jobs:RateLimitPolicyName"] = "SignIn",
        };
        foreach (var job in jobs)
        {
            var hasSchedule = settings?.Keys.Any(key =>
                key.Equals($"Jobs:{job.Name}:IntervalSeconds", StringComparison.Ordinal)
                || key.Equals($"Jobs:{job.Name}:DailyAtUtc", StringComparison.Ordinal)) == true;
            if (!hasSchedule)
            {
                values[$"Jobs:{job.Name}:IntervalSeconds"] = "60";
            }
        }

        foreach (var setting in settings ?? new Dictionary<string, string?>())
        {
            values[setting.Key] = setting.Value;
        }

        Configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(Configuration);
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(Logs));
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddSingleton<IHostApplicationLifetime>(lifetime);
        services.AddSingleton<IJobRunLock>(Lock);
        services.AddSingleton<IJobRunRecorder>(Recorder);
        services.AddSingleton<IJobStateStore>(Store);
        services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource(jobs));
        foreach (var handler in handlers ?? [])
        {
            services.AddSingleton(handler);
        }

        services.AddScheduling(Configuration);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    public FakeTimeProvider TimeProvider { get; }

    public IConfigurationRoot Configuration { get; }

    public CapturingLoggerProvider Logs { get; } = new();

    public InMemoryJobRunLock Lock { get; } = new();

    public InMemoryJobRunRecorder Recorder { get; }

    public InMemoryJobStateStore Store { get; } = new();

    public IServiceProvider Services => provider;

    public JobRunner Runner => provider.GetRequiredService<JobRunner>();

    public JobCallActivity Activity => provider.GetRequiredService<JobCallActivity>();

    public DateTime NowUtc => TimeProvider.GetUtcNow().UtcDateTime;

    public IReadOnlyList<CapturedLogEntry> RunnerLogs =>
        Logs.Entries.Where(entry => entry.Category == typeof(JobRunner).FullName).ToList();

    public async ValueTask DisposeAsync()
    {
        await provider.DisposeAsync();
        lifetime.Dispose();
        Logs.Dispose();
    }
}
