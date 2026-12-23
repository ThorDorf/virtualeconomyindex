using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Seo.Head;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>
/// What every account page has in common. While accounts are switched off the page does not exist (404, also for a POST). It asks
/// for a sign-in unless <see cref="AllowsSignedOut"/>, limits how often one visitor can post, and is never stored by a cache or
/// indexed. It runs before the anti-forgery check, so that a page that is switched off says nothing about itself.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AccountPageAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    private const string RobotsHeaderName = "X-Robots-Tag";
    private const string ReferrerPolicyHeaderName = "Referrer-Policy";

    /// <summary>True for a page that a visitor without a session can use.</summary>
    public bool AllowsSignedOut { get; init; }

    /// <summary>True for a page that exists only when <c>Features:Alerts</c> is on as well.</summary>
    public bool NeedsAlerts { get; init; }

    /// <summary>The page exists only while the weekly email is switched on. The unsubscribe page does not set it: its links must keep working.</summary>
    public bool NeedsNewsletter { get; init; }

    public int Order => -1000;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var httpContext = context.HttpContext;
        var services = httpContext.RequestServices;
        var configuration = services.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>(AccountsOptions.FeatureKey) || (NeedsAlerts && !configuration.GetValue<bool>(Alerts.AlertsOptions.FeatureKey)) || (NeedsNewsletter && !configuration.GetValue<bool>(Newsletter.NewsletterOptions.FeatureKey)))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status404NotFound);
            return;
        }

        // Set when the response starts, so that nothing written later replaces them. The address of a sign-in link holds its
        // token, so no page passes its address on.
        httpContext.Response.OnStarting(static state =>
        {
            var headers = ((HttpResponse)state).Headers;
            headers[HeaderNames.CacheControl] = "private, no-store";
            headers[RobotsHeaderName] = RobotsDirectiveResolver.NoIndexNoFollowDirective;
            headers[ReferrerPolicyHeaderName] = "no-referrer";
            return Task.CompletedTask;
        }, httpContext.Response);

        var isRead = HttpMethods.IsGet(httpContext.Request.Method) || HttpMethods.IsHead(httpContext.Request.Method);
        if (!AllowsSignedOut && httpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = SeeOther(httpContext.Response, AccountPaths.SignInWithReturn(isRead ? httpContext.Request.Path + httpContext.Request.QueryString : httpContext.Request.Path));
            return;
        }

        if (!isRead && !await services.GetRequiredService<IRateLimitGate>().TryAcquireAsync(RateLimitingPolicyNames.AccountWrite, RateLimitPartitionKeys.ForUser(httpContext), httpContext.RequestAborted))
        {
            context.Result = TooManyRequests(httpContext, RateLimitingPolicyNames.AccountWrite);
        }
    }

    /// <summary>A 303, so that the browser reads the next page with a GET.</summary>
    public static StatusCodeResult SeeOther(HttpResponse response, string path)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Headers[HeaderNames.Location] = path;
        return new StatusCodeResult(StatusCodes.Status303SeeOther);
    }

    public static StatusCodeResult TooManyRequests(HttpContext httpContext, string policyName)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var window = httpContext.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value.Get(policyName).WindowSeconds;
        httpContext.Response.Headers[HeaderNames.RetryAfter] = window.ToString(CultureInfo.InvariantCulture);

        // The host answers empty error responses with its error page; the rejection must keep its 429 status.
        if (httpContext.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
        {
            statusCodePages.Enabled = false;
        }

        return new StatusCodeResult(StatusCodes.Status429TooManyRequests);
    }
}
