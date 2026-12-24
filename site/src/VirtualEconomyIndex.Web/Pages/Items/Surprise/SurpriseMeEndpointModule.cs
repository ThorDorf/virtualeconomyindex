using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.Surprise;

/// <summary>
/// "Surprise me": <c>GET /{game}/surprise-me/</c> leads to a random item with a current price (and a picture, in a game that has pictures), or to the game hub while there is none. The answer
/// is never cached and never indexed.
/// </summary>
public sealed class SurpriseMeEndpointModule : IEndpointModule
{
    public const string RoutePattern = "/{gameSlug:game}/surprise-me/";

    /// <summary>The address for a game.</summary>
    public static string PathFor(string gameSlug) => "/" + gameSlug + "/surprise-me/";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(RoutePattern, HandleAsync)
            .AllowAnonymous()
            .WithDisplayName("Surprise me");
    }

    internal static async Task<IResult> HandleAsync(string gameSlug, HttpContext context, ISurpriseItemQuery query)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";

        var slugs = await query.GetItemSlugsAsync(gameSlug, context.RequestAborted);
        return slugs.Count == 0
            ? Results.LocalRedirect("/" + gameSlug + "/")
            : Results.LocalRedirect(ItemPageBodyBuilder.ItemPath(gameSlug, slugs[Random.Shared.Next(slugs.Count)]));
    }
}
