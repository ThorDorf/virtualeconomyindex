
namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>The <c>GamesMenu</c> configuration section: how each game looks in the menu.</summary>
public sealed class GamesMenuOptions
{
    public const string SectionName = "GamesMenu";

    /// <summary>The look of a game by its slug. A game without one is shown by its name alone.</summary>
    public Dictionary<string, GamePicture> Games { get; } = new(StringComparer.Ordinal);
}
