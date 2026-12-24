using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>
/// Leads a visitor who arrives at the home page from one of the video apps to the newest story: in those apps only the address in
/// the profile can be pressed. The home page stays open to them from every page of this site.
/// </summary>
public sealed class StoryLandingMiddleware(RequestDelegate next, VisitSourceReader sourceReader, IOptions<StoryOptions> options)
{
    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        if (HttpMethods.IsGet(request.Method)
            && request.Path == HomeModel.Path
            && !IsFromThisSite(request)
            && options.Value.VideoSources.Contains(sourceReader.Read(request), StringComparer.Ordinal))
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Redirect(StoryPaths.Newest + request.QueryString);
            return Task.CompletedTask;
        }

        return next(context);
    }

    private static bool IsFromThisSite(HttpRequest request) =>
        string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "same-origin", StringComparison.OrdinalIgnoreCase)
        || (Uri.TryCreate(request.Headers[HeaderNames.Referer].ToString(), UriKind.Absolute, out var referrer)
            && string.Equals(referrer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase));
}
