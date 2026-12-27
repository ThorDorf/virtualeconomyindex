using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Features.WarmUp;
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
        services.AddSingleton<ShareCardPictureReader>();
        services.AddSingleton<PageShareCardStore>();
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
        Map(endpoints, ShareCardPaths.PageRoute, AnswerPageAsync);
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

        return await DrawAsync(context, "image/png", async () =>
        {
            var drawing = card.Picture is { } picture
                ? ItemShareCardRenderer.RenderItem(card, picture)
                : new ShareCardDrawing(context.RequestServices.GetRequiredService<IShareCardSvgRenderer>().Render(card), []);
            return await RasteriseAsync(context, drawing, asJpeg: false);
        });
    }

    /// <summary>The card of a page that shows items.</summary>
    private static async Task<IResult> AnswerPageAsync(string page, HttpContext context, PageShareCardStore cards, ShareCardFactory factory)
    {
        if (!page.EndsWith(ShareCardPaths.PageEnding, StringComparison.Ordinal))
        {
            return Results.NotFound();
        }

        var name = page[..^ShareCardPaths.PageEnding.Length];
        var pagePath = name == ShareCardPaths.HomeName ? "/" : $"/{name}/";
        return await DrawAsync(context, "image/jpeg", async () =>
        {
            var card = cards.Find(pagePath) ?? await MakePageAsync(context, pagePath, cards);
            if (card is null || await factory.ForPageAsync(card, context.RequestAborted) is not { } panels)
            {
                return null;
            }

            return await RasteriseAsync(context, ItemShareCardRenderer.RenderPage(card.Title, panels), asJpeg: true);
        });
    }

    /// <summary>
    /// After a restart nothing is known about the page yet, so it is made once, as the warm-up does. In a context of its own,
    /// because making a request ends the current one for everything that asks for "the" request.
    /// </summary>
    private static async Task<PageShareCard?> MakePageAsync(HttpContext context, string pagePath, PageShareCardStore cards)
    {
        var services = context.RequestServices;
        var origin = new Uri(services.GetRequiredService<IOptions<SeoOptions>>().Value.PublicOrigin);
        var pipeline = services.GetRequiredService<RequestPipeline>();
        Task<int?> making;
        using (ExecutionContext.SuppressFlow())
        {
            making = Task.Run(() => pipeline.GetAsync(origin, pagePath, context.RequestAborted), context.RequestAborted);
        }

        await making;
        return cards.Find(pagePath);
    }

    private static Task<byte[]> RasteriseAsync(HttpContext context, ShareCardDrawing drawing, bool asJpeg) => context.RequestServices
        .GetRequiredService<ISvgRasteriser>()
        .RenderAsync(drawing.Svg, ShareCardSvgRenderer.Width, ShareCardSvgRenderer.Height, drawing.Pictures, asJpeg, context.RequestAborted);

    /// <param name="context">The request.</param>
    /// <param name="contentType">The type of the picture.</param>
    /// <param name="draw">Draws it; null when there is nothing to draw.</param>
    private static async Task<IResult> DrawAsync(HttpContext context, string contentType, Func<Task<byte[]?>> draw)
    {
        // Cards that are already drawn come from the output cache and do not count against the limit.
        var services = context.RequestServices;
        var address = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        if (!await services.GetRequiredService<IRateLimitGate>().TryAcquireAsync(RateLimitingPolicyNames.ShareCard, address, context.RequestAborted))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        try
        {
            if (await draw() is not { } picture)
            {
                return Results.NotFound();
            }

            var policy = CachePolicy(services);
            context.Response.Headers.CacheControl = $"public, max-age={policy.BrowserMaximumAgeSeconds}, s-maxage={policy.SharedMaximumAgeSeconds}";
            return Results.Bytes(picture, contentType);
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
