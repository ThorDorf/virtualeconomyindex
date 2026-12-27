using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Overview;

/// <summary>The tools that only this game has, or those of the games that have one each.</summary>
/// <param name="Slug">The slug of the game, or a word for the group.</param>
/// <param name="Name">The heading.</param>
/// <param name="LightHue">The light of the game, or the blue of the name mark.</param>
/// <param name="Cards">The tools.</param>
/// <param name="CardLights">The light of each card, in their order.</param>
public sealed record ToolsOfOneGame(string Slug, string Name, int LightHue, IReadOnlyList<ToolCard> Cards, IReadOnlyList<int> CardLights);
