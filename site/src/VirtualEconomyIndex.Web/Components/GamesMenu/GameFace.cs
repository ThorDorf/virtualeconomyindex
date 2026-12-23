using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What stands for a game.</summary>
/// <param name="Showpiece">The best known item of the game.</param>
/// <param name="ImageKey">A real picture, or null; of the showpiece when <see cref="IsOfShowpiece"/>.</param>
/// <param name="Tint">The colour behind it: the value of <c>data-item-tint</c>.</param>
public sealed record GameFace(GameShowpieceReadModel Showpiece, string? ImageKey, string Tint)
{
    /// <summary>False when the picture shows another item of the game, whose price is not known here.</summary>
    public bool IsOfShowpiece => ImageKey is null || ImageKey == Showpiece.ImageSourceUrl;
}
