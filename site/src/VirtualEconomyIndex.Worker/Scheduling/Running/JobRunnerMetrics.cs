using System.Diagnostics.Metrics;
using VirtualEconomyIndex.Data.Composition.Hosting;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>The job metrics on <see cref="Telemetry.Meter"/>, tagged with <c>job_name</c> and <c>status</c>.</summary>
public static class JobRunnerMetrics
{
    public const string DurationName = "virtualeconomyindex.job.duration";

    public const string RunsName = "virtualeconomyindex.job.runs";

    public const string JobNameTag = "job_name";

    public const string StatusTag = "status";

    private static readonly Histogram<double> Duration =
        Telemetry.Meter.CreateHistogram<double>(DurationName, "s", "Duration of one job step.");

    private static readonly Counter<long> Runs =
        Telemetry.Meter.CreateCounter<long>(RunsName, "{step}", "Job steps that ended, by status.");

    public static void RecordStep(string jobName, string status, TimeSpan duration)
    {
        var tags = new KeyValuePair<string, object?>[] { new(JobNameTag, jobName), new(StatusTag, status) };
        Duration.Record(duration.TotalSeconds, tags);
        Runs.Add(1, tags);
    }
}
