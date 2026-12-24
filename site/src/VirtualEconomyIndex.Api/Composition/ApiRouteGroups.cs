using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>The one way to map an address under <c>/api/v1</c>: request limit, headers and the switch come with it.</summary>
public static partial class ApiRouteGroups
{
    public const string VersionOnePrefix = "/api/v1";

    /// <summary>False, and nothing mapped, while the interface is switched off.</summary>
    public static bool TryMapVersionOneGroup(this IEndpointRouteBuilder endpoints, out RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        group = null!;
        if (!endpoints.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>(ApiOptions.EnabledKey))
        {
            return false;
        }

        var cacheControl = $"public, max-age={endpoints.ServiceProvider.GetRequiredService<IOptions<ApiOptions>>().Value.BrowserCacheSeconds}";
        var logger = endpoints.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ApiRouteGroups).FullName!);
        group = endpoints.MapGroup(VersionOnePrefix);
        group.RequireRateLimiting(ApiRateLimiterPolicy.Name);
        // Link checkers and monitors ask with HEAD, which MapGet alone does not answer.
        ((IEndpointConventionBuilder)group).Add(endpoint =>
        {
            foreach (var methods in endpoint.Metadata.OfType<HttpMethodMetadata>().ToList())
            {
                endpoint.Metadata.Remove(methods);
                endpoint.Metadata.Add(new HttpMethodMetadata([.. methods.HttpMethods, HttpMethods.Head]));
            }
        });
        group.AddEndpointFilter(async (context, next) =>
        {
            // Any site may read the figures from its own pages; nothing here depends on who asks.
            var headers = context.HttpContext.Response.Headers;
            headers[HeaderNames.AccessControlAllowOrigin] = "*";
            headers.CacheControl = cacheControl;
            headers["X-Robots-Tag"] = "noindex";
            try
            {
                return await next(context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The site's own error page would drop the headers above, and a program cannot read it.
                LogUnavailable(logger, exception, context.HttpContext.Request.Path);
                headers.CacheControl = "no-store";
                return ApiAnswers.Unavailable();
            }
        });
        return true;
    }

    /// <summary>Marks figures under the open licence (decision PROD-6): index values and daily closes.</summary>
    public static RouteHandlerBuilder WithOpenLicence(this RouteHandlerBuilder route) => route.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.Link = "<https://creativecommons.org/licenses/by/4.0/>; rel=\"license\"";
        return await next(context);
    });

    [LoggerMessage(Level = LogLevel.Error, Message = "The data interface could not answer {Path}.")]
    private static partial void LogUnavailable(ILogger logger, Exception exception, string path);
}
