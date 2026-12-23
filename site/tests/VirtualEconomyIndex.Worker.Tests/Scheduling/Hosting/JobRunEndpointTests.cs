using System.Net;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

/// <summary><c>GET /jobs/run</c> through the one Web host (architecture section 4.1 steps 1, 2 and 7).</summary>
public sealed class JobRunEndpointTests
{
    private static Uri JobRunUri(string? key) =>
        new(key is null ? "/jobs/run" : "/jobs/run?key=" + Uri.EscapeDataString(key), UriKind.Relative);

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
}
