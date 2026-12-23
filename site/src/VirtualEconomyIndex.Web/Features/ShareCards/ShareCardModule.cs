using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.ShareCards;

/// <summary>
/// The pictures a link to an item, one variant of it, a case, an index or a finished price game shows in Discord, on Reddit and elsewhere (architecture section 3.9).
/// A card is drawn at most once a day per page. When it cannot be drawn, the picture of the whole site is shown instead.
/// </summary>
public sealed partial class ShareCardModule : IFeatureModule, IEndpointModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddSingleton<IShareCardSvgRenderer, ShareCardSvgRenderer>();
        services.AddSingleton<ShareCardLinks>();
        services.AddScoped<ShareCardFactory>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<ShareCardLinks>().IsEnabled)
        {
            return;
        }

        Map(endpoints, ShareCardPaths.ItemRoute, (string gameSlug, string itemSlug, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, factory.ForItemAsync(gameSlug, itemSlug, context.RequestAborted)));
        Map(endpoints, ShareCardPaths.VariantRoute, (string gameSlug, string itemSlug, string variantSlug, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, factory.ForVariantPageAsync(gameSlug, itemSlug, variantSlug, context.RequestAborted)));
        Map(endpoints, ShareCardPaths.CaseRoute, (string gameSlug, string containerSlug, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, factory.ForCaseAsync(gameSlug, containerSlug, context.RequestAborted)));
        Map(endpoints, ShareCardPaths.HigherOrLowerRoute, (string gameSlug, string result, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, factory.ForHigherOrLowerAsync(gameSlug, result, context.RequestAborted)));
        Map(endpoints, ShareCardPaths.ThisOrThatRoute, (string result, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, Task.FromResult(factory.ForThisOrThat(result))));
        Map(endpoints, ShareCardPaths.OnePriceIsALieRoute, (string result, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, Task.FromResult(factory.ForOnePriceIsALie(result))));
        Map(endpoints, ShareCardPaths.TradeOfferRoute, (string result, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, Task.FromResult(factory.ForTradeOffer(result))));
        Map(endpoints, ShareCardPaths.IndexRoute, (string indexSlug, HttpContext context, ShareCardFactory factory) =>
            AnswerAsync(context, factory.ForIndexAsync(indexSlug, context.RequestAborted)));
    }

    private static void Map(IEndpointRouteBuilder endpoints, string route, Delegate handler) => endpoints
        .MapGet(route, handler)
        .AllowAnonymous()
        .CacheOutput(new ShareCardCachePolicy(CachePolicy(endpoints.ServiceProvider)))
        .WithDisplayName("Share card");

    private static CachePolicyOptions CachePolicy(IServiceProvider services) =>
        services.GetRequiredService<IOptions<CachingOptions>>().Value.Policies[OutputCachePolicyNames.ShareCard];

    private static async Task<IResult> AnswerAsync(HttpContext context, Task<ShareCardModel?> reading)
    {
        var card = await reading;
        if (card is null)
        {
            return Results.NotFound();
        }

        // Cards that are already drawn come from the output cache and do not count against the limit.
        var services = context.RequestServices;
        var address = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        if (!await services.GetRequiredService<IRateLimitGate>().TryAcquireAsync(RateLimitingPolicyNames.ShareCard, address, context.RequestAborted))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        try
        {
            var svg = services.GetRequiredService<IShareCardSvgRenderer>().Render(card);
            var picture = await services.GetRequiredService<ISvgRasteriser>()
                .RenderPngAsync(svg, ShareCardSvgRenderer.Width, ShareCardSvgRenderer.Height, context.RequestAborted);
            var policy = CachePolicy(services);
            context.Response.Headers.CacheControl = $"public, max-age={policy.BrowserMaximumAgeSeconds}, s-maxage={policy.SharedMaximumAgeSeconds}";
            return Results.Bytes(picture, "image/png");
        }
#pragma warning disable CA1031 // A server without the native drawing library, or a busy one, still answers with a picture.
        catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogNotDrawn(services.GetRequiredService<ILogger<ShareCardModule>>(), exception, context.Request.Path);
            context.Response.Headers.CacheControl = "no-store";
            return Results.LocalRedirect(services.GetRequiredService<IOptions<SeoOptions>>().Value.DefaultSocialImagePath);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "The share card {Path} could not be drawn.")]
    private static partial void LogNotDrawn(ILogger logger, Exception exception, string path);
}
