using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Analytics;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>
/// Maps <c>GET /go/{marketplaceSlug}/</c> (plan section 5.2 rules 1 to 4, architecture section 7). The target comes only from
/// <see cref="IAffiliateDestinationBuilder"/>; no request value enters it. Every answer carries <c>Cache-Control: no-store</c> and
/// <c>X-Robots-Tag: noindex, nofollow</c>; no cookie is set and only <see cref="OwnVisitCookie"/> is
/// read. A click is logged without a user identifier, programs and we ourselves are not logged, and a failed insert never blocks the redirect. The endpoint is limited by the global <c>Pages</c> limiter (architecture
/// section 3.8), which covers every request that is not exempt.
/// </summary>
public sealed partial class AffiliateRedirectEndpointModule : IEndpointModule
{
    public const string RoutePattern = "/go/{marketplaceSlug}/";
    public const string ItemQueryName = "item";
    public const string VariantQueryName = "variant";
    public const string PlacementQueryName = "placement";
    public const string RobotsHeaderName = "X-Robots-Tag";
    public const string RobotsHeaderValue = "noindex, nofollow";
    public const string CacheControlValue = "no-store";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(RoutePattern, HandleAsync)
            .AllowAnonymous()
            .WithDisplayName("Outbound marketplace redirect");
    }

    internal static async Task<IResult> HandleAsync(
        string marketplaceSlug,
        HttpContext context,
        IAffiliateRedirectVariantResolver variantResolver,
        IAffiliateDestinationBuilder destinationBuilder,
        IAffiliateClickWriter clickWriter,
        CrawlerUserAgentDetector crawlerDetector,
        DailySaltedAddressHasher addressHasher,
        TimeProvider timeProvider,
        ILogger<AffiliateRedirectEndpointModule> logger)
    {
        var request = context.Request;
        context.Response.Headers[HeaderNames.CacheControl] = CacheControlValue;
        context.Response.Headers[RobotsHeaderName] = RobotsHeaderValue;
        var cancellationToken = context.RequestAborted;

        var variant = await variantResolver.ResolveAsync(
            request.Query[ItemQueryName].ToString(),
            request.Query[VariantQueryName].ToString(),
            cancellationToken);
        if (!variant.IsFound)
        {
            return Results.NotFound();
        }

        var destination = await destinationBuilder.BuildAsync(marketplaceSlug, variant.VariantIdentifier, cancellationToken);
        if (destination is null)
        {
            return Results.NotFound();
        }

        var userAgent = request.Headers.UserAgent.ToString();
        if (!crawlerDetector.IsCrawler(userAgent) && IsPerson(context))
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var click = new AffiliateClick
            {
                CreatedAtUtc = now,
                ClickedAtUtc = now,
                MarketplaceIdentifier = destination.MarketplaceIdentifier,
                VariantIdentifier = variant.VariantIdentifier,
                PageType = RefererPageTypeMapper.Map(request.Headers.Referer.ToString(), request).ToString(),
                Placement = AffiliatePlacementParser.Parse(request.Query[PlacementQueryName].ToString()).ToString(),
                IsAffiliateLink = destination.IsAffiliateLink,
                AddressHash = addressHasher.Hash(context.Connection.RemoteIpAddress),
                CountryCode = null,
                DeviceClass = DeviceClassDetector.Detect(request.Headers[DeviceClassDetector.MobileClientHintHeader].ToString(), userAgent),
            };

            try
            {
                await clickWriter.WriteAsync(click, cancellationToken);
            }
#pragma warning disable CA1031 // A failed insert is logged and never blocks the redirect (plan section 5.2).
            catch (Exception exception)
#pragma warning restore CA1031
            {
                LogClickNotWritten(logger, exception, marketplaceSlug);
            }
        }

        return Results.Redirect(destination.Url.AbsoluteUri, permanent: false);
    }

    /// <summary>The same rules as for a visit, so that programs and we ourselves are in neither number: a browser that opens a link says so.</summary>
    private static bool IsPerson(HttpContext context) =>
        string.Equals(context.Request.Headers["Sec-Fetch-Mode"].ToString(), "navigate", StringComparison.OrdinalIgnoreCase)
        && !OwnVisitCookie.IsSet(context.Request)
        && context.RequestServices.GetService<VisitorCheck>()?.IsProgram(context.Request) != true;

    [LoggerMessage(Level = LogLevel.Error, Message = "The outbound click to the marketplace {MarketplaceSlug} was not logged.")]
    private static partial void LogClickNotWritten(ILogger logger, Exception exception, string marketplaceSlug);
}
