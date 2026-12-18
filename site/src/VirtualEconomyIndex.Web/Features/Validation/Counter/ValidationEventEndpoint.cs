using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>
/// <c>POST /validation/events/</c> (task VAL-004): counts one event per day, experiment, arm and event. Anything outside the
/// registry or its dates is 400; crawlers are answered but not counted; the answer is 204 with <c>Cache-Control: no-store</c>.
/// Nothing about the visitor is stored.
/// </summary>
public static class ValidationEventEndpoint
{
    public const string Path = "/validation/events/";

    public const string RejectionBody = "rejected";

    public static IEndpointRouteBuilder MapValidationEvents(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<ValidationOptions>>().Value;
        if (!options.Enabled)
        {
            return endpoints;
        }

        endpoints
            .MapPost(Path, HandleAsync)
            .AllowAnonymous()
            .DisableAntiforgery()
            .RequireRateLimiting(ValidationOptions.RateLimiterPolicyName)
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Validation event counter");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        [FromBody] ValidationEventRequest? request,
        IOptions<ValidationOptions> options,
        CrawlerUserAgentFilter crawlerFilter,
        IValidationEventWriter writer,
        TimeProvider timeProvider)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (request is null || !ExperimentRegistry.IsAllowed(options.Value, request, today))
        {
            // A body keeps the host from re-executing the empty 400 as an error page.
            return Results.Text(RejectionBody, "text/plain", System.Text.Encoding.UTF8, StatusCodes.Status400BadRequest);
        }

        if (!crawlerFilter.IsCrawler(context.Request.Headers.UserAgent.ToString()))
        {
            await writer.IncrementAsync(today, request.ExperimentKey!, request.ArmKey!, request.EventName!, context.RequestAborted).ConfigureAwait(false);
        }

        return Results.NoContent();
    }
}
