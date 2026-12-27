using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.SecurityHeaders;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Works out from one request which visit counters it adds to. Nothing is stored on the visitor's device and nothing about the
/// request is kept, so the numbers are an estimate: a page shown from the browser's own cache is not seen, someone who
/// comes back later counts as another visit, and a program that behaves exactly like a browser is counted.
/// </summary>
public static class VisitEstimator
{
    /// <summary>
    /// The header of a request that a script of this site sends for a page it shows inside the open one. It counts the events of
    /// that page and no page view.
    /// </summary>
    public const string ShownByScriptHeader = "X-Question-Shown";

    private const string EventItemsKey = "VirtualEconomyIndex.Analytics.VisitEvents";

    /// <summary>Notes that this request adds one to <paramref name="counterKey"/>, when a person made it and the page is answered.</summary>
    public static void AddVisitEvent(this HttpContext context, string counterKey)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrEmpty(counterKey);

        if (context.Items[EventItemsKey] is not List<string> events)
        {
            context.Items[EventItemsKey] = events = [];
        }

        events.Add(counterKey);
    }

    /// <summary>The counters a counted page view adds one to; empty when the request does not come from a person opening a page.</summary>
    public static IReadOnlyList<string> KeysOf(HttpContext context, VisitorCheck visitorCheck, VisitSourceReader sourceReader, PageChoiceReader choiceReader, FrameOptions frames)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(visitorCheck);
        ArgumentNullException.ThrowIfNull(sourceReader);
        ArgumentNullException.ThrowIfNull(choiceReader);
        ArgumentNullException.ThrowIfNull(frames);

        var request = context.Request;
        if (IsShownByScript(request))
        {
            return context.Items[EventItemsKey] is List<string> shown && !visitorCheck.IsProgram(request) && !OwnVisitCookie.IsSet(request) ? shown : [];
        }

        if (!IsOpenedInBrowser(request, frames) || (IsReload(request) && context.Response.StatusCode == StatusCodes.Status304NotModified))
        {
            return [];
        }

        var path = request.Path.Value ?? "/";
        var previousPath = PreviousPathOnThisSite(request);
        var isVisitStart = previousPath is null && !IsFetchSite(request, "same-origin");
        if (isVisitStart && IsReload(request))
        {
            return [];
        }

        if (OwnVisitCookie.IsSet(request))
        {
            return isVisitStart ? [VisitCounterKeys.LeftOutOwn] : [];
        }

        if (visitorCheck.FindReason(request) is { } reason)
        {
            return isVisitStart ? [VisitCounterKeys.LeftOutPrograms, VisitCounterKeys.LeftOutProgramsBy(reason)] : [];
        }

        var keys = new List<string>();
        if (context.Items[EventItemsKey] is List<string> events)
        {
            keys.AddRange(events);
        }

        if (string.Equals(previousPath, path, StringComparison.OrdinalIgnoreCase))
        {
            return keys;
        }

        var type = VisitPageTypeMapper.Map(path);
        keys.Add(VisitCounterKeys.Pages);
        keys.Add(VisitCounterKeys.PagesOf(type));
        if (previousPath is not null)
        {
            keys.Add(VisitCounterKeys.OpenedFrom(VisitPageTypeMapper.Map(previousPath)));
            keys.Add(VisitCounterKeys.NextPage(path));
        }
        else if (isVisitStart)
        {
            keys.Add(VisitCounterKeys.Entries);
            keys.Add(VisitCounterKeys.EntriesOn(type));
            keys.Add(VisitCounterKeys.LandedOn(sourceReader.Read(request), path, choiceReader.Read(request.Query)));
        }

        return keys;
    }

    /// <summary>
    /// Every current browser marks the opening of a page with <c>Sec-Fetch-Mode: navigate</c>; most crawlers and scripts do not
    /// send it. A page that is only fetched ahead carries a purpose, and a page inside a frame has another
    /// destination: it counts only where another site may show it, because everywhere else the browser shows nothing.
    /// </summary>
    private static bool IsOpenedInBrowser(HttpRequest request, FrameOptions frames) =>
        string.Equals(request.Headers["Sec-Fetch-Mode"].ToString(), "navigate", StringComparison.OrdinalIgnoreCase)
        && (IsFetchDestination(request, "document") || (IsFetchDestination(request, "iframe") && frames.Allows(request.Path)))
        && string.IsNullOrEmpty(request.Headers["Sec-Purpose"].ToString());

    /// <summary>Browsers do not let a page set the <c>Sec-Fetch</c> headers, so another site cannot send this.</summary>
    private static bool IsShownByScript(HttpRequest request) =>
        request.Headers.ContainsKey(ShownByScriptHeader)
        && IsFetchSite(request, "same-origin");

    private static bool IsFetchDestination(HttpRequest request, string destination) =>
        string.Equals(request.Headers["Sec-Fetch-Dest"].ToString(), destination, StringComparison.OrdinalIgnoreCase);

    private static bool IsFetchSite(HttpRequest request, string site) =>
        string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), site, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A reload says so in <c>Cache-Control</c>, which a browser does not send when it opens a page by a link or an address.
    /// Prices change all the time, so a reloaded page is often a new answer with status 200, and still no other visit.
    /// The page after a sent form carries the header too, so on later pages only an unchanged answer is taken for a reload.
    /// </summary>
    private static bool IsReload(HttpRequest request) => !string.IsNullOrEmpty(request.Headers.CacheControl.ToString());

    /// <summary>The path of the page the visitor came from, or null when it is not a page of this site.</summary>
    private static string? PreviousPathOnThisSite(HttpRequest request) =>
        Uri.TryCreate(request.Headers[HeaderNames.Referer].ToString(), UriKind.Absolute, out var referrer)
        && string.Equals(referrer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
            ? referrer.AbsolutePath
            : null;
}
