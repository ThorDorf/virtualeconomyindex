using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>
/// Sets <c>Cache-Control</c> and <c>Last-Modified</c> of a <see cref="PublicPageModel"/> response (architecture section
/// 3.3, playbook sections 4.7 and 4.9):
/// <list type="bullet">
/// <item>a <see cref="NotFoundResult"/> gets <see cref="CacheControlHeaderBuilder.NotFound"/>;</item>
/// <item>a <see cref="PageResult"/> of a page whose <see cref="OutputCacheAttribute"/> names a policy gets the policy's
/// value (unless the page already set one) and <c>Last-Modified</c> from <see cref="PageMetadata.ContentModifiedAtUtc"/>
/// (omitted when null);</item>
/// <item>a page without an <see cref="OutputCacheAttribute"/> policy gets <see cref="CacheControlHeaderBuilder.PrivateNoStore"/>.</item>
/// </list>
/// Other handlers are not touched.
/// </summary>
public sealed class CacheHeaderPageFilter : IAsyncResultFilter
{
    private readonly ICacheControlHeaderBuilder cacheControlHeaderBuilder;

    public CacheHeaderPageFilter(ICacheControlHeaderBuilder cacheControlHeaderBuilder)
    {
        ArgumentNullException.ThrowIfNull(cacheControlHeaderBuilder);
        this.cacheControlHeaderBuilder = cacheControlHeaderBuilder;
    }

    public Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (context.Controller is PublicPageModel page)
        {
            Apply(context, page.Metadata);
        }

        return next();
    }

    private void Apply(ResultExecutingContext context, PageMetadata metadata)
    {
        var headers = context.HttpContext.Response.Headers;
        if (context.Result is NotFoundResult)
        {
            headers.CacheControl = CacheControlHeaderBuilder.NotFound;
            return;
        }

        var policyName = FindPolicyName(context);
        if (string.IsNullOrEmpty(policyName))
        {
            headers.CacheControl = CacheControlHeaderBuilder.PrivateNoStore;
            return;
        }

        if (context.Result is not PageResult)
        {
            return;
        }

        if (string.IsNullOrEmpty(headers.CacheControl))
        {
            headers.CacheControl = cacheControlHeaderBuilder.Build(policyName);
        }

        if (metadata.ContentModifiedAtUtc is { } contentModifiedAtUtc)
        {
            headers.LastModified = HeaderUtilities.FormatDate(ToUniversalOffset(contentModifiedAtUtc));
        }
    }

    /// <summary>The policy name of the endpoint's <see cref="OutputCacheAttribute"/>, or null when there is none.</summary>
    private static string? FindPolicyName(ResultExecutingContext context)
    {
        var attribute = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<OutputCacheAttribute>()
            ?? context.ActionDescriptor.EndpointMetadata?.OfType<OutputCacheAttribute>().LastOrDefault();
        return attribute?.PolicyName;
    }

    private static DateTimeOffset ToUniversalOffset(DateTime value)
    {
        var universal = value.Kind switch
        {
            DateTimeKind.Local => value.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => value,
        };
        return new DateTimeOffset(universal, TimeSpan.Zero);
    }
}
