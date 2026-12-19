using Microsoft.AspNetCore.Diagnostics;
using VirtualEconomyIndex.Web.Seo.Normalisation;

namespace VirtualEconomyIndex.Web.Seo.Redirects;

/// <summary>
/// Answers a renamed or merged path with one 301 to its final URL and a page created in error with 410 (decision URL-5).
/// It runs before <see cref="CanonicalPathMiddleware"/> and looks the path up in its normalised form, so that one hop
/// reaches the final URL.
/// </summary>
public sealed class RedirectMiddleware
{
    public const string CacheControlValue = "public, max-age=3600";

    private readonly RequestDelegate next;
    private readonly ICanonicalPathResolver resolver;
    private readonly IRedirectTable redirectTable;

    public RedirectMiddleware(RequestDelegate next, ICanonicalPathResolver resolver, IRedirectTable redirectTable)
    {
        this.next = next;
        this.resolver = resolver;
        this.redirectTable = redirectTable;
    }

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
        {
            return next(context);
        }

        var canonical = resolver.Resolve(request.Path.Value ?? "/", request.QueryString.Value ?? string.Empty);
        if (!redirectTable.TryGet(canonical.Path, out var entry))
        {
            return next(context);
        }

        var response = context.Response;
        response.Headers.CacheControl = CacheControlValue;
        if (entry.StatusCode == StatusCodes.Status301MovedPermanently && entry.ToPath is not null)
        {
            // The resolved query string has `page=1` removed and keeps every other parameter in its original order.
            response.StatusCode = StatusCodes.Status301MovedPermanently;
            response.Headers.Location = new PathString(entry.ToPath).ToUriComponent() + canonical.QueryString;
        }
        else
        {
            // The 410 keeps its empty body: the host's status code pages would otherwise re-execute `/errors/410/`
            // and answer that page's status instead.
            var statusCodePages = context.Features.Get<IStatusCodePagesFeature>();
            if (statusCodePages is not null)
            {
                statusCodePages.Enabled = false;
            }

            response.StatusCode = StatusCodes.Status410Gone;
        }

        return Task.CompletedTask;
    }
}
