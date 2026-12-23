using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What stands for a game.</summary>
/// <param name="Showpiece">The best known item of the game.</param>
/// <param name="ImageKey">Its real picture, or null.</param>
/// <param name="Tint">The colour behind it: the value of <c>data-item-tint</c>.</param>
public sealed record GameFace(GameShowpieceReadModel Showpiece, string? ImageKey, string Tint);
