using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What stands for a game.</summary>
/// <param name="ImageKey">A real picture, or null.</param>
/// <param name="Tint">The colour behind it: the value of <c>data-item-tint</c>.</param>
/// <param name="FillsTile">True for a picture with a background of its own, which fills its tile.</param>
/// <param name="Showpiece">The best known item of the game with its price, or null; the picture can show another item.</param>
/// <param name="LightHue">The hue, in steps of ten degrees, of the light behind its items.</param>
public sealed record GameFace(string? ImageKey, string Tint, bool FillsTile, GameShowpieceReadModel? Showpiece, int LightHue)
{
    /// <summary>A game without a picture and without prices.</summary>
    public static GameFace None { get; } = new(null, ItemTint.ItemTintColour.AttributeValue(null), false, null, NeutralLightHue);

    /// <summary>The blue of the name mark.</summary>
    public const int NeutralLightHue = 260;
}
