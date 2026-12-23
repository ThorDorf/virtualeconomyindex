using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>Finds what stands for a game wherever games are listed: the real picture of its best known item, else the one chosen in the configuration, never a drawing. The query is cached.</summary>
public sealed class GameFaces(IGameShowpieceQuery showpieceQuery, IOptions<GamesMenuOptions> options, IItemPictureColour pictureColour)
{
    /// <summary>The face of every game with a priced item, by the slug of the game.</summary>
    public async Task<IReadOnlyDictionary<string, GameFace>> GetAsync(CancellationToken cancellationToken) =>
        (await showpieceQuery.GetAsync(cancellationToken)).ToDictionary(
            showpiece => showpiece.GameSlug,
            showpiece => ItemDrawing.RealPicture(showpiece.ImageSourceUrl) is { Length: > 0 } picture
                ? new GameFace(showpiece, picture, ItemTintColour.AttributeValue(pictureColour.GetHueStep(picture, showpiece.GameSlug)))
                : new GameFace(showpiece, options.Value.Games.GetValueOrDefault(showpiece.GameSlug)?.Picture, TintWithoutPicture(showpiece.GameSlug)),
            StringComparer.Ordinal);

    /// <summary>The colour of a game that has no picture.</summary>
    public string TintWithoutPicture(string gameSlug) => ItemTintColour.AttributeValue(options.Value.Games.GetValueOrDefault(gameSlug)?.Tint);
}
