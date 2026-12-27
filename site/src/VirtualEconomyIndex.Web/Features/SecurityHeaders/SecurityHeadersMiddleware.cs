using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.Advertising.SlotPolicy;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Adds the security headers of architecture section 3.8 to every response when it starts, including error responses
/// and responses of re-executed error pages. <c>Strict-Transport-Security</c> only over HTTPS.
/// A page that can never show advertising keeps the strict content security policy when advertising is on.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, SecurityHeaderValues values, IOptions<SecurityHeadersOptions> options)
{
    public const string ReferrerPolicyHeaderName = "Referrer-Policy";

    public const string PermissionsPolicyHeaderName = "Permissions-Policy";

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Read before the pipeline runs: an error page is served under a path of its own.
        var path = context.Request.Path;
        var policy = options.Value.Frames.Allows(path) ? values.FramedContentSecurityPolicy
            : ForbiddenAdvertisingPaths.Contains(path) ? values.ContentSecurityPolicy
            : values.AdvertisingContentSecurityPolicy;
        context.Response.OnStarting(
            static state =>
            {
                var (httpContext, headerValues, contentSecurityPolicy) = ((HttpContext, SecurityHeaderValues, string))state;
                var headers = httpContext.Response.Headers;
                if (httpContext.Request.IsHttps)
                {
                    headers[HeaderNames.StrictTransportSecurity] = headerValues.StrictTransportSecurity;
                }

                headers[HeaderNames.XContentTypeOptions] = headerValues.ContentTypeOptions;
                headers[ReferrerPolicyHeaderName] = headerValues.ReferrerPolicy;
                headers[PermissionsPolicyHeaderName] = headerValues.PermissionsPolicy;
                headers[HeaderNames.ContentSecurityPolicy] =
                    httpContext.GetEndpoint()?.Metadata.GetMetadata<ContentSecurityPolicyMetadata>()?.Policy ?? contentSecurityPolicy;
                return Task.CompletedTask;
            },
            (context, values, policy));
        return next(context);
    }
}
