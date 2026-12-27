using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

/// <summary>
/// <c>POST /go/ebay/pressed/</c>: counts one press on a link to eBay. eBay wants the link to lead straight to it, so the page
/// (<c>ebay-link.js</c>) reports the press. Only the number of the day is kept; programs and we ourselves are not counted.
/// </summary>
public sealed class EbayPressEndpointModule : IEndpointModule
{
    public const string RoutePattern = "/go/ebay/pressed/";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapPost(RoutePattern, Handle).AllowAnonymous().DisableAntiforgery().WithDisplayName("Press on a link to eBay");
    }

    internal static IResult Handle(HttpContext context, TimeProvider timeProvider)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        if (string.Equals(context.Request.Headers["Sec-Fetch-Site"].ToString(), "same-origin", StringComparison.OrdinalIgnoreCase)
            && !OwnVisitCookie.IsSet(context.Request)
            && context.RequestServices.GetService<VisitorCheck>()?.IsProgram(context.Request) == false)
        {
            // Registered together with the check, when the counter is switched on.
            context.RequestServices.GetRequiredService<PageViewCounterStore>().Add(DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime), VisitCounterKeys.EbayPresses, 1);
            context.RequestServices.GetRequiredService<PageViewCounterFlusher>().NotifyViewCounted();
        }

        return Results.NoContent();
    }
}
