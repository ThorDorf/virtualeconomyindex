using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Adds the security headers of architecture section 3.8 to every response when it starts, including error responses
/// and responses of re-executed error pages. <c>Strict-Transport-Security</c> only over HTTPS.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next, SecurityHeaderValues values)
{
    public const string ReferrerPolicyHeaderName = "Referrer-Policy";

    public const string PermissionsPolicyHeaderName = "Permissions-Policy";

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.OnStarting(
            static state =>
            {
                var (httpContext, headerValues) = ((HttpContext, SecurityHeaderValues))state;
                var headers = httpContext.Response.Headers;
                if (httpContext.Request.IsHttps)
                {
                    headers[HeaderNames.StrictTransportSecurity] = headerValues.StrictTransportSecurity;
                }

                headers[HeaderNames.XContentTypeOptions] = headerValues.ContentTypeOptions;
                headers[ReferrerPolicyHeaderName] = headerValues.ReferrerPolicy;
                headers[PermissionsPolicyHeaderName] = headerValues.PermissionsPolicy;
                headers[HeaderNames.ContentSecurityPolicy] =
                    httpContext.GetEndpoint()?.Metadata.GetMetadata<ContentSecurityPolicyMetadata>()?.Policy ?? headerValues.ContentSecurityPolicy;
                return Task.CompletedTask;
            },
            (context, values));
        return next(context);
    }
}
