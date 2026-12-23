using System.Reflection;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// <c>GET /health</c> (decisions HOST-5 and HOST-7, architecture section 3.8): 200 <c>{"status":"healthy"}</c> when the
/// database answers within 2 seconds and no migration is pending, otherwise 503
/// <c>{"status":"unhealthy","reason":"…"}</c>. Always <c>Cache-Control: no-store</c>; anonymous, not rate limited, not
/// output cached, and exempt from the trailing-slash rule. The publish workflow polls it after every upload.
/// The healthy answer also says what the jobs did since the process started (<see cref="JobCallActivity"/>); stopped jobs do not
/// make the site unhealthy, because its pages still work. <c>version</c> is the commit the program was built from.
/// </summary>
public static class HealthEndpoints
{
    public const string Path = "/health";

    public const string HealthyStatus = "healthy";

    public const string UnhealthyStatus = "unhealthy";

    // The .NET SDK writes "1.0.0+<commit>" when it builds from a repository.
    private static readonly string? Version = typeof(HealthEndpoints).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+').ElementAtOrDefault(1);

    public static IEndpointRouteBuilder MapVirtualEconomyIndexHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(Path, HandleAsync)
            .AllowAnonymous()
            .DisableRateLimiting()
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Health");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(HttpContext context, DatabaseHealthProbe probe, JobCallActivity activity)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";

        var problem = await probe.FindProblemAsync(context.RequestAborted).ConfigureAwait(false);
        return problem is null
            ? Results.Json(new HealthyResponse(HealthyStatus, Version, activity.Current), statusCode: StatusCodes.Status200OK)
            : Results.Json(new UnhealthyResponse(UnhealthyStatus, problem), statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    private sealed record HealthyResponse(string Status, string? Version, JobCallActivity.Snapshot Jobs);

    private sealed record UnhealthyResponse(string Status, string Reason);
}
