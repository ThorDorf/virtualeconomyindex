using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// Fills the host's rate limiter (architecture section 3.8): the global limiter <see cref="RateLimitingPolicyNames.Pages"/>
/// per address on every request except <see cref="ExemptPaths"/>, re-executed error pages and our own link graph crawl, a named policy for every
/// other limiter, and rejections as 429 with <c>Retry-After</c> and <c>Cache-Control: no-store</c>, never re-executed as an error page.
/// </summary>
public sealed class RateLimiterOptionsSetup(
    IOptions<RateLimitingOptions> rateLimitingOptions,
    LinkGraphCrawlerCredential crawlerCredential) : IConfigureOptions<RateLimiterOptions>
{
    /// <summary>
    /// Never limited by <see cref="RateLimitingPolicyNames.Pages"/>: the health probe of the publish workflow, and the
    /// URL cron, which always comes from the same simply.com address (<c>/jobs/run</c> limits itself with
    /// <see cref="RateLimitingPolicyNames.SignIn"/>), and the commands of the Discord bot, which all come from the addresses
    /// of Discord, are signed and are limited per server. The data interface counts by itself, per key or per address.
    /// </summary>
    public static IReadOnlyList<PathString> ExemptPaths { get; } = [new("/health"), new("/jobs/run"), new("/webhooks/discord"), new("/webhooks/telegram"), new("/images/games"), new(ApiRouteGroups.VersionOnePrefix)];

    private const string ExemptPartitionKey = "exempt";

    public void Configure(RateLimiterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var limits = rateLimitingOptions.Value;
        var pages = limits.Get(RateLimitingPolicyNames.Pages);
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => IsExempt(context)
            ? RateLimitPartition.GetNoLimiter(ExemptPartitionKey)
            : RateLimitPartition.GetFixedWindowLimiter(RateLimitPartitionKeys.ForAddress(context), _ => CreateWindow(pages)));

        foreach (var limiterName in RateLimitingPolicyNames.All.Where(limiterName => limiterName != RateLimitingPolicyNames.Pages))
        {
            var definition = limits.Get(limiterName);
            Func<HttpContext, string> partitionKey = limiterName == RateLimitingPolicyNames.AccountWrite
                ? RateLimitPartitionKeys.ForUser
                : RateLimitPartitionKeys.ForAddress;
            options.AddPolicy(limiterName, context => RateLimitPartition.GetFixedWindowLimiter(partitionKey(context), _ => CreateWindow(definition)));
        }

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = (context, _) =>
        {
            WriteRejectionHeaders(context.HttpContext.Response, context.Lease);
            return ValueTask.CompletedTask;
        };
    }

    public static FixedWindowRateLimiterOptions CreateWindow(RateLimitDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = definition.PermitLimit,
            Window = definition.Window,
            QueueLimit = 0,
            AutoReplenishment = true,
        };
    }

    public static void WriteRejectionHeaders(HttpResponse response, RateLimitLease lease)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(lease);

        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (long)Math.Ceiling(retryAfter.TotalSeconds));
            response.Headers[HeaderNames.RetryAfter] = seconds.ToString(CultureInfo.InvariantCulture);
        }

        response.Headers[HeaderNames.CacheControl] = "no-store";

        // The host re-executes empty error responses at /errors/{0}/; a rejection must keep its 429 status.
        var statusCodePages = response.HttpContext.Features.Get<IStatusCodePagesFeature>();
        if (statusCodePages is not null)
        {
            statusCodePages.Enabled = false;
        }
    }

    private bool IsExempt(HttpContext context)
    {
        if (context.Features.Get<IStatusCodeReExecuteFeature>() is not null
            || context.Features.Get<IExceptionHandlerFeature>() is not null
            || crawlerCredential.IsMatch(context.Request.Headers[LinkGraphCrawlerCredential.HeaderName]))
        {
            return true;
        }

        var path = context.Request.Path;
        return ExemptPaths.Any(exemptPath => path.StartsWithSegments(exemptPath, StringComparison.OrdinalIgnoreCase));
    }
}
