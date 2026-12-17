using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class JobScheduleReaderDueTests
{
    private static DateTime Utc(int year, int month, int day, int hour, int minute)
    {
        return new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);
    }

    private static JobScheduleOptions IntervalJob(int intervalSeconds, bool enabled = true, bool runAtStartup = false)
    {
        return new JobScheduleOptions("IntervalJob", enabled, intervalSeconds, null, 600, runAtStartup, [], null);
    }

    private static JobScheduleOptions DailyJob(
        int hour,
        int minute,
        IReadOnlyList<DayOfWeek>? daysOfWeek = null,
        int? dayOfMonth = null,
        bool runAtStartup = false)
    {
        return new JobScheduleOptions("DailyJob", true, null, new TimeOnly(hour, minute), 600, runAtStartup, daysOfWeek ?? [], dayOfMonth);
    }

    private static JobProgressSnapshot NeverCompleted(DateTime firstSeenAtUtc)
    {
        return new JobProgressSnapshot(false, null, null, firstSeenAtUtc);
    }

    private static JobProgressSnapshot Completed(DateTime lastCompletedRunStartedAtUtc, DateTime firstSeenAtUtc)
    {
        return new JobProgressSnapshot(false, lastCompletedRunStartedAtUtc.AddSeconds(5), lastCompletedRunStartedAtUtc, firstSeenAtUtc);
    }

    private static readonly DateTime FirstSeen = Utc(2026, 12, 1, 8, 0);

    [Fact]
    public void A_disabled_job_is_never_due()
    {
        var now = Utc(2026, 12, 15, 12, 0);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(60, enabled: false), NeverCompleted(FirstSeen), now));
    }

    [Fact]
    public void Pending_work_of_a_disabled_job_is_not_due()
    {
        var now = Utc(2026, 12, 15, 12, 0);
        var progress = new JobProgressSnapshot(true, now.AddMinutes(-5), null, FirstSeen);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(60, enabled: false), progress, now));
    }

    [Fact]
    public void Pending_work_is_due_since_the_last_step_finished()
    {
        var now = Utc(2026, 12, 15, 12, 0);
        var lastStepFinished = now.AddMinutes(-5);
        var progress = new JobProgressSnapshot(true, lastStepFinished, now.AddMinutes(-1), FirstSeen);

        Assert.Equal(lastStepFinished, JobScheduleReader.GetDueSinceUtc(IntervalJob(86400), progress, now));
        Assert.Equal(lastStepFinished, JobScheduleReader.GetDueSinceUtc(DailyJob(23, 0), progress, now));
    }

    [Fact]
    public void An_interval_job_that_never_completed_is_due_since_it_was_first_seen()
    {
        var now = Utc(2026, 12, 15, 12, 0);

        Assert.Equal(FirstSeen, JobScheduleReader.GetDueSinceUtc(IntervalJob(600), NeverCompleted(FirstSeen), now));
    }

    [Fact]
    public void An_interval_job_is_due_once_its_interval_has_passed_since_its_last_completed_run_started()
    {
        var lastRun = Utc(2026, 12, 15, 12, 0);
        var progress = Completed(lastRun, FirstSeen);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(600), progress, lastRun.AddSeconds(599)));
        Assert.Equal(lastRun.AddSeconds(600), JobScheduleReader.GetDueSinceUtc(IntervalJob(600), progress, lastRun.AddSeconds(600)));
    }

    [Fact]
    public void An_interval_job_three_intervals_late_is_due_once_and_missed_intervals_are_not_replayed()
    {
        var lastRun = Utc(2026, 12, 15, 12, 0);
        var now = lastRun.AddSeconds(3 * 600);

        var dueSince = JobScheduleReader.GetDueSinceUtc(IntervalJob(600), Completed(lastRun, FirstSeen), now);

        Assert.Equal(lastRun.AddSeconds(600), dueSince);

        // After the one run at now completes, the job waits a full interval again.
        var afterRun = Completed(now, FirstSeen);
        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(600), afterRun, now.AddSeconds(1)));
        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(600), afterRun, now.AddSeconds(599)));
    }

    [Fact]
    public void An_interval_shorter_than_the_call_interval_is_due_at_every_call()
    {
        var lastRun = Utc(2026, 12, 15, 12, 0);

        Assert.NotNull(JobScheduleReader.GetDueSinceUtc(IntervalJob(15), Completed(lastRun, FirstSeen), lastRun.AddSeconds(300)));
    }

    [Fact]
    public void A_daily_job_is_due_since_its_scheduled_time_today()
    {
        var now = Utc(2026, 12, 15, 5, 3);
        var progress = Completed(Utc(2026, 12, 14, 5, 1), FirstSeen);

        Assert.Equal(Utc(2026, 12, 15, 5, 0), JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0), progress, now));
    }

    [Fact]
    public void A_daily_job_is_not_due_again_after_it_completed_today()
    {
        var now = Utc(2026, 12, 15, 18, 0);
        var progress = Completed(Utc(2026, 12, 15, 5, 1), FirstSeen);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0), progress, now));
    }

    [Fact]
    public void A_daily_job_before_its_time_is_due_since_yesterday_when_yesterday_was_missed()
    {
        var now = Utc(2026, 12, 15, 4, 0);
        var progress = Completed(Utc(2026, 12, 13, 5, 1), FirstSeen);

        Assert.Equal(Utc(2026, 12, 14, 5, 0), JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0), progress, now));
    }

    [Fact]
    public void A_daily_job_first_seen_after_its_time_today_waits_until_tomorrow()
    {
        var firstSeen = Utc(2026, 12, 15, 9, 0);
        var job = DailyJob(5, 0);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, NeverCompleted(firstSeen), Utc(2026, 12, 15, 9, 5)));
        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, NeverCompleted(firstSeen), Utc(2026, 12, 16, 4, 59)));
        Assert.Equal(Utc(2026, 12, 16, 5, 0), JobScheduleReader.GetDueSinceUtc(job, NeverCompleted(firstSeen), Utc(2026, 12, 16, 5, 0)));
    }

    [Fact]
    public void A_daily_job_first_seen_before_its_time_today_is_due_today()
    {
        var firstSeen = Utc(2026, 12, 15, 3, 0);

        Assert.Equal(
            Utc(2026, 12, 15, 5, 0),
            JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0), NeverCompleted(firstSeen), Utc(2026, 12, 15, 5, 5)));
    }

    [Fact]
    public void Run_at_startup_makes_a_job_that_never_completed_due_since_it_was_first_seen()
    {
        var firstSeen = Utc(2026, 12, 15, 9, 0);
        var now = Utc(2026, 12, 15, 9, 5);

        Assert.Equal(firstSeen, JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0, runAtStartup: true), NeverCompleted(firstSeen), now));
        Assert.Equal(firstSeen, JobScheduleReader.GetDueSinceUtc(IntervalJob(600, runAtStartup: true), NeverCompleted(firstSeen), now));
    }

    [Fact]
    public void Run_at_startup_does_not_matter_once_the_job_completed()
    {
        var now = Utc(2026, 12, 15, 18, 0);
        var progress = Completed(Utc(2026, 12, 15, 5, 1), FirstSeen);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(DailyJob(5, 0, runAtStartup: true), progress, now));
    }

    [Fact]
    public void A_monday_job_asked_on_a_tuesday_is_due_since_monday_when_monday_was_missed()
    {
        // 2026-12-14 is a Monday, 2026-12-15 a Tuesday.
        var job = DailyJob(7, 0, daysOfWeek: [DayOfWeek.Monday]);
        var tuesday = Utc(2026, 12, 15, 12, 0);

        Assert.Equal(Utc(2026, 12, 14, 7, 0), JobScheduleReader.GetDueSinceUtc(job, Completed(Utc(2026, 12, 7, 7, 1), FirstSeen), tuesday));
    }

    [Fact]
    public void A_monday_job_asked_on_a_tuesday_is_not_due_after_it_ran_on_monday()
    {
        var job = DailyJob(7, 0, daysOfWeek: [DayOfWeek.Monday]);
        var tuesday = Utc(2026, 12, 15, 12, 0);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, Completed(Utc(2026, 12, 14, 7, 2), FirstSeen), tuesday));
    }

    [Fact]
    public void A_monday_job_first_seen_on_a_tuesday_waits_for_the_next_monday()
    {
        var job = DailyJob(7, 0, daysOfWeek: [DayOfWeek.Monday]);
        var firstSeen = Utc(2026, 12, 15, 10, 0);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, NeverCompleted(firstSeen), Utc(2026, 12, 20, 23, 0)));
        Assert.Equal(Utc(2026, 12, 21, 7, 0), JobScheduleReader.GetDueSinceUtc(job, NeverCompleted(firstSeen), Utc(2026, 12, 21, 7, 5)));
    }

    [Fact]
    public void A_first_of_the_month_job_is_due_across_a_year_end()
    {
        var job = DailyJob(0, 10, dayOfMonth: 1);
        var lastRun = Utc(2026, 12, 1, 0, 12);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, Completed(lastRun, FirstSeen), Utc(2026, 12, 31, 23, 59)));
        Assert.Null(JobScheduleReader.GetDueSinceUtc(job, Completed(lastRun, FirstSeen), Utc(2027, 1, 1, 0, 9)));
        Assert.Equal(Utc(2027, 1, 1, 0, 10), JobScheduleReader.GetDueSinceUtc(job, Completed(lastRun, FirstSeen), Utc(2027, 1, 1, 0, 10)));
        Assert.Equal(Utc(2027, 1, 1, 0, 10), JobScheduleReader.GetDueSinceUtc(job, Completed(lastRun, FirstSeen), Utc(2027, 1, 20, 9, 0)));
    }

    [Fact]
    public void A_due_time_after_now_is_not_due()
    {
        var now = Utc(2026, 12, 15, 12, 0);

        Assert.Null(JobScheduleReader.GetDueSinceUtc(IntervalJob(600), NeverCompleted(now.AddMinutes(1)), now));
    }
}
