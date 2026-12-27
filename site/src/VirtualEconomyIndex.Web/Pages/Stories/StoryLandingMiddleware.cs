using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>
/// Leads viewers of our videos to the stories. A visitor who arrives at the home page from one of the video apps sees all of them:
/// in those apps only the address in the profile can be pressed. The home page stays open to them from every page of this site.
/// Whoever types the short address that a video shows, such as <c>/whip/</c>, gets the story of that video.
/// </summary>
public sealed class StoryLandingMiddleware(
    RequestDelegate next,
    VisitSourceReader sourceReader,
    IOptions<StoryOptions> options,
    IOptions<VisitorOptions> visitorOptions,
    TimeProvider timeProvider)
{
    /// <summary>The mark of a typed short address, a campaign of <c>Analytics:Visitors:Sources</c>.</summary>
    private const string TypedAddressMark = "?utm_source=film";

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        if (HttpMethods.IsGet(request.Method) && FindStorySlug(request.Path) is { } storySlug)
        {
            var isTyped = !request.QueryString.HasValue
                && string.Equals(sourceReader.Read(request), visitorOptions.Value.NoAddressSource, StringComparison.Ordinal);
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Redirect(StoryPaths.Of(storySlug) + (isTyped ? TypedAddressMark : request.QueryString.Value));
            return Task.CompletedTask;
        }

        if (HttpMethods.IsGet(request.Method)
            && request.Path == HomeModel.Path
            && !IsFromThisSite(request)
            && options.Value.VideoSources.Contains(sourceReader.Read(request), StringComparer.Ordinal))
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Redirect(StoryPaths.All + request.QueryString);
            return Task.CompletedTask;
        }

        return next(context);
    }

    /// <summary>The story whose short address this is, once its video is out.</summary>
    private string? FindStorySlug(PathString path)
    {
        var name = path.Value?.Trim('/');
        return string.IsNullOrEmpty(name)
            ? null
            : options.Value.Items
                .Where(entry => string.Equals(entry.Key, name, StringComparison.OrdinalIgnoreCase) && entry.Value.PublishedAt <= timeProvider.GetUtcNow())
                .Select(entry => entry.Key)
                .FirstOrDefault();
    }

    private static bool IsFromThisSite(HttpRequest request) =>
        string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "same-origin", StringComparison.OrdinalIgnoreCase)
        || (Uri.TryCreate(request.Headers[HeaderNames.Referer].ToString(), UriKind.Absolute, out var referrer)
            && string.Equals(referrer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase));
}
