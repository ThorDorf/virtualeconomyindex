using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>
/// Answers one 301 to the canonical form of a GET or HEAD URL (rule 2 of architecture section 3.1). An unencrypted request to the
/// public host goes to <c>Seo:PublicOrigin</c>, except the job runner, because the simply.com URL cron does not follow redirects.
/// </summary>
public sealed class CanonicalPathMiddleware
{
    public const string CacheControlValue = "public, max-age=3600";

    private static readonly PathString JobsPath = new("/jobs");

    private readonly RequestDelegate next;
    private readonly ICanonicalPathResolver resolver;
    private readonly Uri publicOrigin;

    public CanonicalPathMiddleware(RequestDelegate next, ICanonicalPathResolver resolver, IOptions<SeoOptions> seoOptions)
    {
        ArgumentNullException.ThrowIfNull(seoOptions);
        this.next = next;
        this.resolver = resolver;
        publicOrigin = new Uri(seoOptions.Value.PublicOrigin);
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
        var needsEncryption = NeedsEncryption(request);
        if (!canonical.Changed && !needsEncryption)
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
        context.Response.Headers.Location = (needsEncryption ? publicOrigin.GetLeftPart(UriPartial.Authority) : string.Empty)
            + new PathString(canonical.Path).ToUriComponent() + canonical.QueryString;
        context.Response.Headers.CacheControl = CacheControlValue;
        return Task.CompletedTask;
    }

    private bool NeedsEncryption(HttpRequest request) =>
        !request.IsHttps
        && publicOrigin.Scheme == Uri.UriSchemeHttps
        && string.Equals(request.Host.Host, publicOrigin.Host, StringComparison.OrdinalIgnoreCase)
        && !request.Path.StartsWithSegments(JobsPath, StringComparison.OrdinalIgnoreCase);
}
