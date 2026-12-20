using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

public sealed class OwnerStatusEvaluatorTests
{
    private const int CallIntervalSeconds = 300;

    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly OwnerStatusEvaluator evaluator = new(OwnerStatusTestOptions.Create(), CallIntervalSeconds);

    [Theory]
    [InlineData(0, StatusLevel.Ok)]
    [InlineData(599, StatusLevel.Ok)]
    [InlineData(600, StatusLevel.Warning)]
    [InlineData(899, StatusLevel.Warning)]
    [InlineData(900, StatusLevel.Error)]
    public void The_last_call_is_judged_in_call_intervals(int secondsAgo, StatusLevel expected)
    {
        var call = new JobRunCallStatus(Now.AddSeconds(-secondsAgo - 1), Now.AddSeconds(-secondsAgo), "summary");

        Assert.Equal(expected, evaluator.JobRunCall(call, Now));
    }

    [Fact]
    public void A_call_that_was_never_recorded_is_an_error()
    {
        Assert.Equal(StatusLevel.Error, evaluator.JobRunCall(new JobRunCallStatus(null, null, null), Now));
    }

    [Theory]
    [InlineData(0, StatusLevel.Ok)]
    [InlineData(1, StatusLevel.Ok)]
    [InlineData(2, StatusLevel.Warning)]
    [InlineData(3, StatusLevel.Error)]
    [InlineData(10, StatusLevel.Error)]
    public void A_job_is_judged_by_its_consecutive_failures(int failures, StatusLevel expected)
    {
        Assert.Equal(expected, evaluator.Job(Job(failures, hasPendingWork: false, currentRunStartedAtUtc: null), Now));
    }

    [Theory]
    [InlineData(59, StatusLevel.Ok)]
    [InlineData(61, StatusLevel.Warning)]
    public void Pending_work_for_more_than_an_hour_is_a_warning(int minutesPending, StatusLevel expected)
    {
        Assert.Equal(expected, evaluator.Job(Job(0, hasPendingWork: true, currentRunStartedAtUtc: Now.AddMinutes(-minutesPending)), Now));
    }

    [Fact]
    public void Old_pending_work_that_is_no_longer_pending_is_fine()
    {
        Assert.Equal(StatusLevel.Ok, evaluator.Job(Job(0, hasPendingWork: false, currentRunStartedAtUtc: Now.AddHours(-5)), Now));
    }

    [Theory]
    [InlineData(14, StatusLevel.Ok)]
    [InlineData(15, StatusLevel.Warning)]
    [InlineData(59, StatusLevel.Warning)]
    [InlineData(60, StatusLevel.Error)]
    public void A_connector_is_judged_by_the_time_since_its_last_success(int minutesAgo, StatusLevel expected)
    {
        var connector = Connector(lastAttemptAtUtc: Now, lastSuccessAtUtc: Now.AddMinutes(-minutesAgo), failures: 0);

        Assert.Equal(expected, evaluator.Connector(connector, Now));
    }

    [Theory]
    [InlineData(0, StatusLevel.Warning)]
    [InlineData(2, StatusLevel.Warning)]
    [InlineData(3, StatusLevel.Error)]
    public void A_connector_that_never_succeeded_is_judged_by_its_failures(int failures, StatusLevel expected)
    {
        var connector = Connector(lastAttemptAtUtc: Now, lastSuccessAtUtc: null, failures: failures);

        Assert.Equal(expected, evaluator.Connector(connector, Now));
    }

    [Fact]
    public void A_connector_that_was_never_attempted_is_fine()
    {
        Assert.Equal(StatusLevel.Ok, evaluator.Connector(Connector(null, null, 0), Now));
    }

    [Theory]
    [InlineData(100, 100, StatusLevel.Ok)]
    [InlineData(80, 100, StatusLevel.Ok)]
    [InlineData(79, 100, StatusLevel.Warning)]
    [InlineData(50, 100, StatusLevel.Warning)]
    [InlineData(49, 100, StatusLevel.Error)]
    [InlineData(0, 0, StatusLevel.Ok)]
    public void The_fresh_share_is_judged_in_percent(long fresh, long total, StatusLevel expected)
    {
        Assert.Equal(expected, evaluator.FreshShare(new FreshShareRow("Marketplace", total, fresh)));
    }

    [Theory]
    [InlineData(69, StatusLevel.Ok)]
    [InlineData(70, StatusLevel.Warning)]
    [InlineData(84, StatusLevel.Warning)]
    [InlineData(85, StatusLevel.Error)]
    public void The_database_size_is_judged_against_the_plan_limit(int percentOfLimit, StatusLevel expected)
    {
        Assert.Equal(expected, evaluator.DatabaseSize((long)Math.Ceiling(percentOfLimit * OwnerStatusTestOptions.DatabaseSizeLimitBytes / 100.0)));
    }

    [Theory]
    [InlineData(400, StatusLevel.Ok)]
    [InlineData(401, StatusLevel.Warning)]
    [InlineData(600, StatusLevel.Warning)]
    [InlineData(601, StatusLevel.Error)]
    public void The_working_set_is_judged_in_megabytes(int megabytes, StatusLevel expected)
    {
        Assert.Equal(expected, evaluator.WorkingSet(megabytes * 1024L * 1024L));
    }

    private static JobStatusRow Job(int failures, bool hasPendingWork, DateTime? currentRunStartedAtUtc) =>
        new("Job", null, null, null, null, null, null, null, hasPendingWork, currentRunStartedAtUtc, null, failures);

    private static ConnectorStatusRow Connector(DateTime? lastAttemptAtUtc, DateTime? lastSuccessAtUtc, int failures) =>
        new("Connector", lastAttemptAtUtc, lastSuccessAtUtc, 200, failures, null, 0, 0, 0, 0, "Closed");
}
