using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.SecurityHeaders;
using VirtualEconomyIndex.Web.Features.WarmUp;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Counts one page view per public HTML answer with status 200 to a <c>GET</c>, per Coordinated Universal Time day
/// (HOST-7), and the visit estimate of <see cref="VisitEstimator"/> (WEB-061). It reads no cookie but <see cref="OwnVisitCookie"/>, sets no header and keeps nothing about the request.
/// </summary>
public sealed class PageViewCounterMiddleware(
    RequestDelegate next,
    PageViewCounterStore store,
    PageViewCrawlerFilter crawlerFilter,
    VisitorCheck visitorCheck,
    VisitSourceReader sourceReader,
    PageChoiceReader choiceReader,
    PageViewCounterFlusher flusher,
    IOptions<PageViewCounterOptions> options,
    IOptions<SecurityHeadersOptions> securityOptions,
    TimeProvider timeProvider)
{
    public const string HtmlContentTypePrefix = "text/html";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        await next(context);

        if (RequestPipeline.IsWarmUp(context)
            || !HttpMethods.IsGet(context.Request.Method)
            || context.Response.StatusCode is not (StatusCodes.Status200OK or StatusCodes.Status304NotModified)
            || context.Response.ContentType?.StartsWith(HtmlContentTypePrefix, StringComparison.OrdinalIgnoreCase) != true
            || IsExcludedPath(context.Request.Path.Value)
            || crawlerFilter.IsCrawler(context.Request.Headers[HeaderNames.UserAgent].ToString()))
        {
            return;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (context.Response.StatusCode == StatusCodes.Status200OK)
        {
            store.Add(today, PageViewCounterFlusher.SourceKey, 1);
        }

        foreach (var key in VisitEstimator.KeysOf(context, visitorCheck, sourceReader, choiceReader, securityOptions.Value.Frames))
        {
            store.Add(today, key, 1);
        }

        flusher.NotifyViewCounted();
    }

    private bool IsExcludedPath(string? path)
    {
        var value = path ?? string.Empty;
        foreach (var prefix in options.Value.ExcludedPathPrefixes)
        {
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
