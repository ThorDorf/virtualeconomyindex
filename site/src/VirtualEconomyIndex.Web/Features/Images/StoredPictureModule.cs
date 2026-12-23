using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Serves the pictures of <see cref="StoredPictureStore"/>. There is always a picture: the kept one, else the source's, else our drawing.</summary>
public sealed class StoredPictureModule : IEndpointModule
{
    public const string BasePath = "/images/games/";

    private const int ShortAgeSeconds = 600;

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints
            .MapGet(BasePath + "{folder}/{identifier:int:min(0)}.gif", AnswerAsync)
            .AllowAnonymous()
            .DisableRateLimiting() // A wall of a hundred pictures is one page, not a hundred.
            .WithDisplayName("Item picture");
    }

    private static async Task<IResult> AnswerAsync(string folder, int identifier, HttpContext context, StoredPictureStore store, IOptions<ItemImageOptions> options)
    {
        if (!options.Value.StoredPictures.TryGetValue(folder, out var source))
        {
            return Results.NotFound();
        }

        var (path, isMissing) = await store.GetAsync(folder, identifier, context.RequestAborted);
        var age = path is null ? ShortAgeSeconds : options.Value.StoredPictureMaximumAgeSeconds;
        context.Response.Headers.CacheControl = string.Create(CultureInfo.InvariantCulture, $"public, max-age={age}");
        return path is not null ? Results.File(path, "image/gif", lastModified: File.GetLastWriteTimeUtc(path))
            : isMissing ? Results.LocalRedirect(options.Value.MissingPicturePath)
            : Results.Redirect(source + identifier.ToString(CultureInfo.InvariantCulture));
    }
}
