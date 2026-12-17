using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// Maps <c>GET /jobs/run?key=&lt;Owner:Key&gt;[&amp;job=&lt;Name&gt;]</c>, the call of the simply.com URL cron (architecture
/// section 4.1). A wrong or missing key, no configured key, or an unknown job answers 404; <c>Jobs:Enabled</c> false
/// answers 503 <c>jobs are switched off</c>; otherwise the answer is the plain-text report of the call. Every answer
/// carries <c>Cache-Control: no-store</c> and <c>X-Robots-Tag: noindex</c>; the endpoint is never output-cached and
/// carries the rate limit policy named by <c>Jobs:RateLimitPolicyName</c>.
/// </summary>
public sealed class JobRunEndpointModule : IEndpointModule
{
    public const string Path = "/jobs/run";

    public const string KeyQueryParameterName = "key";

    public const string JobQueryParameterName = "job";

    public const string ContentType = "text/plain; charset=utf-8";

    public const string SwitchedOffText = "jobs are switched off";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var policyName = endpoints.ServiceProvider.GetRequiredService<IOptions<JobRunnerOptions>>().Value.RateLimitPolicyName;
        endpoints
            .MapGet(Path, HandleAsync)
            .AllowAnonymous()
            .CacheOutput(policy => policy.NoCache())
            .RequireRateLimiting(policyName)
            .WithDisplayName("Job run");
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IConfiguration configuration,
        IOptionsMonitor<JobRunnerOptions> options,
        JobRegistry registry,
        JobRunner runner)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        context.Response.Headers["X-Robots-Tag"] = "noindex";

        var suppliedKey = context.Request.Query[KeyQueryParameterName].ToString();
        if (!OwnerKeyComparison.IsAccepted(suppliedKey, configuration[OwnerKeyComparison.ConfigurationKey]))
        {
            return Results.NotFound();
        }

        if (!options.CurrentValue.Enabled)
        {
            return Results.Text(SwitchedOffText + "\n", ContentType, statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var jobName = context.Request.Query[JobQueryParameterName].ToString();
        if (jobName.Length > 0 && !registry.Contains(jobName))
        {
            return Results.NotFound();
        }

        // Not the request's token: when the URL cron stops waiting, the call still finishes its steps (architecture section 4.1).
        var report = await runner.RunCallAsync(jobName.Length > 0 ? jobName : null, CancellationToken.None).ConfigureAwait(false);
        var statusCode = report.Outcome == JobRunCallOutcome.TableMissing
            ? StatusCodes.Status500InternalServerError
            : StatusCodes.Status200OK;
        return Results.Text(report.ToText(), ContentType, statusCode: statusCode);
    }
}
