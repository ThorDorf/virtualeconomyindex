using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>
/// Finds what stands for a game wherever games are listed: the picture of a famous item chosen in the configuration, else that
/// of its showpiece, never a drawing. The query is cached.
/// </summary>
public sealed class GameFaces(IGameShowpieceQuery showpieceQuery, IOptions<GamesMenuOptions> options, IItemPictureColour pictureColour)
{
    /// <summary>The face of every game, by the slug of the game.</summary>
    public async Task<IReadOnlyDictionary<string, GameFace>> GetAsync(CancellationToken cancellationToken)
    {
        var showpieces = (await showpieceQuery.GetAsync(cancellationToken)).ToDictionary(showpiece => showpiece.GameSlug, StringComparer.Ordinal);
        return options.Value.Games.Keys.Union(showpieces.Keys, StringComparer.Ordinal).ToDictionary(
            gameSlug => gameSlug,
            gameSlug => CreateFace(gameSlug, showpieces.GetValueOrDefault(gameSlug)),
            StringComparer.Ordinal);
    }

    private GameFace CreateFace(string gameSlug, GameShowpieceReadModel? showpiece)
    {
        var game = options.Value.Games.GetValueOrDefault(gameSlug);
        var picture = game?.Picture ?? ItemDrawing.RealPicture(showpiece?.ImageSourceUrl);
        var tint = string.IsNullOrEmpty(picture) ? game?.Tint : pictureColour.GetHueStep(picture, gameSlug);
        return new GameFace(string.IsNullOrEmpty(picture) ? null : picture, ItemTintColour.AttributeValue(tint), game?.FillsTile == true, showpiece, game?.LightHue ?? GameFace.NeutralLightHue);
    }
}
