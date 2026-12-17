using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>When <see cref="SeoOptions.ForceNoIndex"/> is true, adds <c>X-Robots-Tag: noindex, nofollow</c> to every response.</summary>
public sealed class ForcedNoIndexMiddleware
{
    public const string HeaderName = "X-Robots-Tag";
    public const string HeaderValue = "noindex, nofollow";

    private readonly RequestDelegate next;
    private readonly IOptions<SeoOptions> seoOptions;

    public ForcedNoIndexMiddleware(RequestDelegate next, IOptions<SeoOptions> seoOptions)
    {
        this.next = next;
        this.seoOptions = seoOptions;
    }

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (seoOptions.Value.ForceNoIndex)
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = HeaderValue;
                return Task.CompletedTask;
            });
        }

        return next(context);
    }
}
