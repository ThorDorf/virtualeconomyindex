using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// Turns <c>Jobs:&lt;Name&gt;</c> into a <see cref="JobScheduleOptions"/> and decides whether a job is due
/// (architecture sections 4.1 and 8).
/// </summary>
public static class JobScheduleReader
{
    /// <summary>The configuration section that holds every job schedule.</summary>
    public const string JobsSectionName = "Jobs";

    /// <summary>The name prefix of the per-connector polling jobs, <c>ConnectorPollingJob:&lt;Connector&gt;</c>.</summary>
    public const string ConnectorPollingJobNamePrefix = "ConnectorPollingJob:";

    private const string DailyTimeFormat = "HH:mm";
    private const int MinimumDayOfMonth = 1;
    private const int MaximumDayOfMonth = 28;

    // A DayOfMonth job has a scheduled day in every month and a DaysOfWeek job in every week,
    // so the latest scheduled time is always found within this many days.
    private const int DaysSearchedBackForScheduledTime = 62;

    private static readonly Dictionary<string, DayOfWeek> EnglishDayNames =
        Enum.GetValues<DayOfWeek>().ToDictionary(day => day.ToString(), day => day, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Reads the schedule of <paramref name="jobName"/> from <c>Jobs:&lt;jobName&gt;</c>. A name with <c>:</c>
    /// (<c>ConnectorPollingJob:Skinport</c>) addresses the nested section. A <c>ConnectorPollingJob:&lt;Connector&gt;</c>
    /// job with no <c>IntervalSeconds</c> uses <c>Connectors:&lt;Connector&gt;:PollingIntervalSeconds</c>.
    /// <c>StartupDelaySeconds</c> is accepted and ignored.
    /// </summary>
    /// <exception cref="JobConfigurationException">The section is missing or a key is invalid; the message names the job and the key.</exception>
    public static JobScheduleOptions Read(IConfiguration configuration, string jobName)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        var sectionPath = ConfigurationPath.Combine(JobsSectionName, jobName);
        var section = configuration.GetSection(sectionPath);
        if (!section.Exists())
        {
            throw new JobConfigurationException(jobName, sectionPath, "is missing: every job needs a schedule section.");
        }

        var enabled = ReadBoolean(section, jobName, "Enabled") ?? true;
        var runAtStartup = ReadBoolean(section, jobName, "RunAtStartup") ?? false;
        var timeoutSeconds = ReadInteger(section, jobName, "TimeoutSeconds") ?? JobScheduleOptions.DefaultTimeoutSeconds;
        if (timeoutSeconds < 1)
        {
            throw new JobConfigurationException(jobName, KeyOf(section, "TimeoutSeconds"), "must be at least 1.");
        }

        var dailyAtUtc = ReadDailyTime(section, jobName);
        var (intervalSeconds, intervalKey) = ReadInterval(configuration, section, jobName);

        if (intervalSeconds is null && dailyAtUtc is null)
        {
            throw new JobConfigurationException(
                jobName, KeyOf(section, "IntervalSeconds"), "is missing: set exactly one of IntervalSeconds and DailyAtUtc.");
        }

        if (intervalSeconds is not null && dailyAtUtc is not null)
        {
            throw new JobConfigurationException(
                jobName, intervalKey, "is set together with DailyAtUtc: set exactly one of IntervalSeconds and DailyAtUtc.");
        }

        if (intervalSeconds < 1)
        {
            throw new JobConfigurationException(jobName, intervalKey, "must be at least 1.");
        }

        var daysOfWeek = ReadDaysOfWeek(section, jobName);
        var dayOfMonth = ReadInteger(section, jobName, "DayOfMonth");

        if (daysOfWeek.Count > 0 && dayOfMonth is not null)
        {
            throw new JobConfigurationException(
                jobName, KeyOf(section, "DayOfMonth"), "is set together with DaysOfWeek: set at most one of them.");
        }

        if (daysOfWeek.Count > 0 && dailyAtUtc is null)
        {
            throw new JobConfigurationException(jobName, KeyOf(section, "DaysOfWeek"), "needs DailyAtUtc.");
        }

        if (dayOfMonth is not null && dailyAtUtc is null)
        {
            throw new JobConfigurationException(jobName, KeyOf(section, "DayOfMonth"), "needs DailyAtUtc.");
        }

        if (dayOfMonth is < MinimumDayOfMonth or > MaximumDayOfMonth)
        {
            throw new JobConfigurationException(
                jobName, KeyOf(section, "DayOfMonth"), $"must be from {MinimumDayOfMonth} to {MaximumDayOfMonth}.");
        }

        return new JobScheduleOptions(jobName, enabled, intervalSeconds, dailyAtUtc, timeoutSeconds, runAtStartup, daysOfWeek, dayOfMonth);
    }

    /// <summary>
    /// Returns the time from which the job is due, or null when it is not due (architecture section 4.1 step 5).
    /// A disabled job is never due. Pending work is due since the last step finished. A job with
    /// <see cref="JobScheduleOptions.RunAtStartup"/> that never completed is due since it was first seen. An interval job
    /// with no completed run is due since it was first seen, otherwise since the start of its last completed run plus the
    /// interval; missed intervals are never replayed. A daily job is due since its latest scheduled time at or before
    /// <paramref name="nowUtc"/> when that time is later than the start of its last completed run or, when it never
    /// completed, later than the time it was first seen. A time after <paramref name="nowUtc"/> means not due.
    /// </summary>
    public static DateTime? GetDueSinceUtc(JobScheduleOptions schedule, JobProgressSnapshot progress, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(progress);

        var dueSinceUtc = GetCandidateDueSinceUtc(schedule, progress, nowUtc);
        return dueSinceUtc is not null && dueSinceUtc.Value <= nowUtc ? dueSinceUtc : null;
    }

    private static DateTime? GetCandidateDueSinceUtc(JobScheduleOptions schedule, JobProgressSnapshot progress, DateTime nowUtc)
    {
        if (!schedule.Enabled)
        {
            return null;
        }

        if (progress.HasPendingWork)
        {
            return progress.LastStepFinishedAtUtc ?? progress.FirstSeenAtUtc;
        }

        var lastCompletedRunStartedAtUtc = progress.LastCompletedRunStartedAtUtc;
        if (lastCompletedRunStartedAtUtc is null && schedule.RunAtStartup)
        {
            return progress.FirstSeenAtUtc;
        }

        if (schedule.IntervalSeconds is { } intervalSeconds)
        {
            return lastCompletedRunStartedAtUtc is null
                ? progress.FirstSeenAtUtc
                : lastCompletedRunStartedAtUtc.Value.AddSeconds(intervalSeconds);
        }

        if (schedule.DailyAtUtc is { } dailyAtUtc)
        {
            var latestScheduledAtUtc = GetLatestScheduledTimeUtc(schedule, dailyAtUtc, nowUtc);
            var mustBeLaterThanUtc = lastCompletedRunStartedAtUtc ?? progress.FirstSeenAtUtc;
            return latestScheduledAtUtc > mustBeLaterThanUtc ? latestScheduledAtUtc : null;
        }

        return null;
    }

    private static DateTime? GetLatestScheduledTimeUtc(JobScheduleOptions schedule, TimeOnly dailyAtUtc, DateTime nowUtc)
    {
        var today = DateOnly.FromDateTime(nowUtc);
        for (var daysBack = 0; daysBack <= DaysSearchedBackForScheduledTime; daysBack++)
        {
            var day = today.AddDays(-daysBack);
            var scheduledAtUtc = day.ToDateTime(dailyAtUtc, DateTimeKind.Utc);
            if (scheduledAtUtc > nowUtc || !IsScheduledDay(schedule, day))
            {
                continue;
            }

            return scheduledAtUtc;
        }

        return null;
    }

    private static bool IsScheduledDay(JobScheduleOptions schedule, DateOnly day)
    {
        if (schedule.DayOfMonth is { } dayOfMonth)
        {
            return day.Day == dayOfMonth;
        }

        return schedule.DaysOfWeek.Count == 0 || schedule.DaysOfWeek.Contains(day.DayOfWeek);
    }

    private static (int? IntervalSeconds, string Key) ReadInterval(IConfiguration configuration, IConfigurationSection section, string jobName)
    {
        var intervalSeconds = ReadInteger(section, jobName, "IntervalSeconds");
        if (intervalSeconds is not null
            || !jobName.StartsWith(ConnectorPollingJobNamePrefix, StringComparison.Ordinal)
            || jobName.Length == ConnectorPollingJobNamePrefix.Length)
        {
            return (intervalSeconds, KeyOf(section, "IntervalSeconds"));
        }

        var connectorName = jobName[ConnectorPollingJobNamePrefix.Length..];
        var connectorSection = configuration.GetSection(ConfigurationPath.Combine("Connectors", connectorName));
        return (ReadInteger(connectorSection, jobName, "PollingIntervalSeconds"), KeyOf(connectorSection, "PollingIntervalSeconds"));
    }

    private static TimeOnly? ReadDailyTime(IConfigurationSection section, string jobName)
    {
        var value = ReadValue(section, "DailyAtUtc");
        if (value is null)
        {
            return null;
        }

        if (!TimeOnly.TryParseExact(value, DailyTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            throw new JobConfigurationException(
                jobName, KeyOf(section, "DailyAtUtc"), $"has the value '{value}', which is not a time in the format {DailyTimeFormat}.");
        }

        return time;
    }

    private static List<DayOfWeek> ReadDaysOfWeek(IConfigurationSection section, string jobName)
    {
        var daysSection = section.GetSection("DaysOfWeek");
        var names = string.IsNullOrWhiteSpace(daysSection.Value)
            ? daysSection.GetChildren().Select(child => child.Value).ToList()
            : [daysSection.Value];

        var days = new List<DayOfWeek>();
        foreach (var name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!EnglishDayNames.TryGetValue(name.Trim(), out var day))
            {
                throw new JobConfigurationException(
                    jobName, daysSection.Path, $"contains '{name}', which is not an English day name such as Monday.");
            }

            if (!days.Contains(day))
            {
                days.Add(day);
            }
        }

        return days;
    }

    private static bool? ReadBoolean(IConfigurationSection section, string jobName, string key)
    {
        var value = ReadValue(section, key);
        if (value is null)
        {
            return null;
        }

        if (!bool.TryParse(value, out var result))
        {
            throw new JobConfigurationException(jobName, KeyOf(section, key), $"has the value '{value}', which is not true or false.");
        }

        return result;
    }

    private static int? ReadInteger(IConfigurationSection section, string jobName, string key)
    {
        var value = ReadValue(section, key);
        if (value is null)
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            throw new JobConfigurationException(jobName, KeyOf(section, key), $"has the value '{value}', which is not a whole number.");
        }

        return result;
    }

    private static string? ReadValue(IConfigurationSection section, string key)
    {
        var value = section[key];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string KeyOf(IConfigurationSection section, string key)
    {
        return ConfigurationPath.Combine(section.Path, key);
    }
}
