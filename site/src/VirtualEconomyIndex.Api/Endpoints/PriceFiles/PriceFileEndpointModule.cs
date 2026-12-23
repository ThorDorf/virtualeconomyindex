using System.IO.Compression;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Api.Endpoints.PriceFiles;

/// <summary>
/// Every current price of a game in one answer, under the names of Steam's market, for a request with a key. Like the other
/// addresses it holds our own reference price only (decision DATA-5).
/// </summary>
public sealed class PriceFileEndpointModule : IEndpointModule
{
    private const string Gzip = "gzip";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (endpoints.TryMapVersionOneGroup(out var group))
        {
            // Not in the output cache, which would hold the whole file in memory.
            group.MapGet("/games/{gameSlug}/prices", Get);
        }
    }

    private static IResult Get(string gameSlug, HttpContext httpContext, PriceFileStore store, IOptions<ApiOptions> options)
    {
        var headers = httpContext.Response.Headers;
        headers.CacheControl = "no-store";
        if (ApiKeyMiddleware.Ticket(httpContext)?.Key is null)
        {
            return Results.Problem("This file needs a key, which is free: see /api/docs/. Send it as Authorization: Bearer YOUR_KEY.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!options.Value.GameSlugs.Contains(gameSlug))
        {
            return ApiAnswers.NotFound("There are no figures for this game. GET /api/v1/games lists the games.");
        }

        if (store.Find(gameSlug) is not { } file)
        {
            return ApiAnswers.Unavailable();
        }

        // A shared cache must not hand the file to somebody without a key.
        headers.CacheControl = $"private, max-age={options.Value.BrowserCacheSeconds}";
        headers.Vary = HeaderNames.AcceptEncoding;
        var acceptsGzip = httpContext.Request.GetTypedHeaders().AcceptEncoding.Any(encoding => encoding.Value.Equals(Gzip, StringComparison.OrdinalIgnoreCase) && encoding.Quality is null or > 0);
        Stream content = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (acceptsGzip)
        {
            headers.ContentEncoding = Gzip;
        }
        else
        {
            content = new GZipStream(content, CompressionMode.Decompress);
        }

        var version = $"\"{file.MadeAtUtc:yyyyMMddHHmmss}{(acceptsGzip ? "-" + Gzip : string.Empty)}\"";
        return Results.Stream(content, "application/json; charset=utf-8", lastModified: file.MadeAtUtc, entityTag: new EntityTagHeaderValue(version));
    }
}
