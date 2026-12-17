using System.Net;
using VirtualEconomyIndex.Worker.Scheduling.Running;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

/// <summary><c>GET /jobs/run</c> through the one Web host (architecture section 4.1 steps 1, 2 and 7).</summary>
public sealed class JobRunEndpointTests
{
    private static Uri JobRunUri(string? key, string? jobName = null)
    {
        var query = new List<string>();
        if (key is not null)
        {
            query.Add("key=" + Uri.EscapeDataString(key));
        }

        if (jobName is not null)
        {
            query.Add("job=" + Uri.EscapeDataString(jobName));
        }

        return new Uri("/jobs/run" + (query.Count > 0 ? "?" + string.Join('&', query) : string.Empty), UriKind.Relative);
    }

    [Fact]
    public async Task The_owner_key_runs_the_due_jobs_and_answers_plain_text()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job]);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("noindex", string.Join(',', response.Headers.GetValues("X-Robots-Tag")));
        var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("AlphaJob Succeeded processed=1 failed=0 remaining=unknown milliseconds=", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("budget milliseconds=", lines[1], StringComparison.Ordinal);
        Assert.Single(job.Contexts);
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("")]
    [InlineData(null)]
    public async Task A_wrong_or_missing_key_answers_404(string? key)
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job]);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(JobRunUri(key));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(job.Contexts);
        Assert.Equal(0, factory.Lock.AcquiredCount);
    }

    [Fact]
    public async Task No_configured_key_answers_404_whatever_key_is_sent()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job], new Dictionary<string, string?> { ["Owner:Key"] = string.Empty });
        using var client = factory.CreateClient();

        using var withKey = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));
        using var empty = await client.GetAsync(JobRunUri(string.Empty));

        Assert.Equal(HttpStatusCode.NotFound, withKey.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, empty.StatusCode);
        Assert.Empty(job.Contexts);
    }

    [Fact]
    public async Task Switched_off_jobs_answer_503_and_run_nothing()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job], new Dictionary<string, string?> { ["Jobs:Enabled"] = "false" });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("jobs are switched off\n", await response.Content.ReadAsStringAsync());
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("noindex", string.Join(',', response.Headers.GetValues("X-Robots-Tag")));
        Assert.Empty(job.Contexts);
        Assert.Equal(0, factory.Lock.AcquiredCount);
    }

    [Fact]
    public async Task The_job_parameter_runs_a_job_that_is_not_due_and_an_unknown_name_answers_404()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job]);
        factory.Store.Seed(JobStateRecord.CreateNew("AlphaJob", DateTime.UtcNow.AddDays(-1)) with { LastCompletedRunStartedAtUtc = DateTime.UtcNow });
        using var client = factory.CreateClient();

        using var notDue = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));
        using var named = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey, "AlphaJob"));
        using var unknown = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey, "NoSuchJob"));

        Assert.Equal(HttpStatusCode.OK, notDue.StatusCode);
        Assert.Equal(HttpStatusCode.OK, named.StatusCode);
        Assert.StartsWith("AlphaJob Succeeded", await named.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Single(job.Contexts);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task A_held_lock_answers_another_call_is_running()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        using var factory = new JobRunWebApplicationFactory([job]);
        factory.Lock.IsHeldElsewhere = true;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("another call is running\n", await response.Content.ReadAsStringAsync());
        Assert.Empty(job.Contexts);
    }

    [Fact]
    public async Task A_missing_table_answers_500_with_an_error_that_names_it()
    {
        using var factory = new JobRunWebApplicationFactory([ScriptedJob.Completing("AlphaJob")]);
        factory.Recorder.IsTableMissing = true;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("error: The table job_runs does not exist.", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_eleventh_call_within_15_minutes_is_answered_429_by_the_SignIn_policy()
    {
        using var factory = new JobRunWebApplicationFactory([]);
        using var client = factory.CreateClient();

        for (var call = 0; call < 10; call++)
        {
            using var allowed = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using var rejected = await client.GetAsync(JobRunUri(JobRunWebApplicationFactory.OwnerKey));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
        Assert.Equal(10, factory.Lock.AcquiredCount);
    }
}
