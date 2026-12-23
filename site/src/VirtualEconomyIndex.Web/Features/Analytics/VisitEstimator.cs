using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Works out from one request which visit counters it adds to. Nothing is stored on the visitor's device and nothing about the
/// request is kept, so the numbers are an estimate: a page shown from the browser's own cache is not seen, a reloaded first
/// page counts as another visit, and a program that behaves like a browser is counted.
/// </summary>
public static class VisitEstimator
{
    private const string HeadlessBrowserToken = "HeadlessChrome";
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
    public static IReadOnlyList<string> KeysOf(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        if (IsShownByScript(request))
        {
            return context.Items[EventItemsKey] is List<string> shown ? shown : [];
        }

        if (!IsOpenedByPerson(request) || IsReloadOfUnchangedPage(context))
        {
            return [];
        }

        var keys = new List<string>();
        if (context.Items[EventItemsKey] is List<string> events)
        {
            keys.AddRange(events);
        }

        var path = request.Path.Value ?? "/";
        var previousPath = PreviousPathOnThisSite(request);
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
        }
        else if (!string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "same-origin", StringComparison.OrdinalIgnoreCase))
        {
            keys.Add(VisitCounterKeys.Entries);
            keys.Add(VisitCounterKeys.EntriesOn(type));
        }

        return keys;
    }

    /// <summary>
    /// Every current browser marks the opening of a page with <c>Sec-Fetch-Mode: navigate</c>; most crawlers and scripts do not
    /// send it. A page that is only fetched ahead carries a purpose, and a page inside a frame has another destination.
    /// </summary>
    private static bool IsOpenedByPerson(HttpRequest request) =>
        string.Equals(request.Headers["Sec-Fetch-Mode"].ToString(), "navigate", StringComparison.OrdinalIgnoreCase)
        && string.Equals(request.Headers["Sec-Fetch-Dest"].ToString(), "document", StringComparison.OrdinalIgnoreCase)
        && string.IsNullOrEmpty(request.Headers["Sec-Purpose"].ToString())
        && !request.Headers.UserAgent.ToString().Contains(HeadlessBrowserToken, StringComparison.OrdinalIgnoreCase);

    /// <summary>Browsers do not let a page set the <c>Sec-Fetch</c> headers, so another site cannot send this.</summary>
    private static bool IsShownByScript(HttpRequest request) =>
        request.Headers.ContainsKey(ShownByScriptHeader)
        && string.Equals(request.Headers["Sec-Fetch-Site"].ToString(), "same-origin", StringComparison.OrdinalIgnoreCase)
        && !request.Headers.UserAgent.ToString().Contains(HeadlessBrowserToken, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// An unchanged page that the browser asked for again answers 304. Someone coming back to it is a visit; someone reloading
    /// it is not, and a reload says so in <c>Cache-Control</c>.
    /// </summary>
    private static bool IsReloadOfUnchangedPage(HttpContext context) =>
        context.Response.StatusCode == StatusCodes.Status304NotModified
        && !string.IsNullOrEmpty(context.Request.Headers.CacheControl.ToString());

    /// <summary>The path of the page the visitor came from, or null when it is not a page of this site.</summary>
    private static string? PreviousPathOnThisSite(HttpRequest request) =>
        Uri.TryCreate(request.Headers[HeaderNames.Referer].ToString(), UriKind.Absolute, out var referrer)
        && string.Equals(referrer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase)
            ? referrer.AbsolutePath
            : null;
}
