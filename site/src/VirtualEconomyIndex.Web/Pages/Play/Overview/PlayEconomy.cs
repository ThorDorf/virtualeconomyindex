using VirtualEconomyIndex.Web.Components.GamesMenu;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>A game whose items "Higher or lower" can ask about.</summary>
/// <param name="Name">The name of the game.</param>
/// <param name="Path">The address of its round.</param>
/// <param name="Face">Its picture and colour.</param>
public sealed record PlayEconomy(string Name, string Path, GameFace Face);
