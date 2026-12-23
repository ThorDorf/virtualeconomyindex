using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>An answer given before the address was reached. It is never stored, and a script on another website can read it.</summary>
internal static class ApiRefusal
{
    public static Task WriteAsync(HttpContext httpContext, int statusCode, string detail, long? retryAfterSeconds = null)
    {
        var headers = httpContext.Response.Headers;
        if (retryAfterSeconds is { } seconds)
        {
            headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        headers.CacheControl = "no-store";
        headers[HeaderNames.AccessControlAllowOrigin] = "*";
        return Results.Problem(detail, statusCode: statusCode).ExecuteAsync(httpContext);
    }
}
