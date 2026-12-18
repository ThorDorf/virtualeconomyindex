using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.GameSwitcher;

/// <summary>
/// The header menu that links to each game hub (design document section 4.6). It is plain navigation: the markup works
/// without JavaScript, and the menu script only closes the menu on Escape and on an outside click.
/// </summary>
public sealed class GameSwitcherViewComponent : ViewComponent
{
    private const string AllGamesPath = "/";

    private readonly IStringLocalizer<GameSwitcherViewComponent> localizer;

    public GameSwitcherViewComponent(IStringLocalizer<GameSwitcherViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the menu.</summary>
    /// <param name="games">The games to link to, in the order they are shown. Required.</param>
    /// <param name="currentGame">The slug of the game the page belongs to; <c>null</c> on pages that belong to no game.
    /// A slug that is not in <paramref name="games"/> is treated as no game.</param>
    public IViewComponentResult Invoke(IReadOnlyList<GameSwitcherEntry> games, string? currentGame = null)
    {
        ArgumentNullException.ThrowIfNull(games);

        foreach (var game in games)
        {
            ArgumentNullException.ThrowIfNull(game);
            ArgumentException.ThrowIfNullOrWhiteSpace(game.Slug);
            ArgumentException.ThrowIfNullOrWhiteSpace(game.Name);
        }

        var allGamesLabel = localizer["AllGames"].Value;
        var current = string.IsNullOrWhiteSpace(currentGame)
            ? null
            : games.FirstOrDefault(game => string.Equals(game.Slug, currentGame, StringComparison.Ordinal));

        var items = new List<GameSwitcherItem>(games.Count + 1)
        {
            new(allGamesLabel, AllGamesPath, IsCurrent: current is null),
        };

        foreach (var game in games)
        {
            items.Add(new GameSwitcherItem(game.Name, "/" + game.Slug + "/", IsCurrent: current is not null && game.Slug == current.Slug));
        }

        var summaryLabel = current?.Name ?? allGamesLabel;

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/GameSwitcher/Default.cshtml", new GameSwitcherViewModel(summaryLabel, items));
    }
}
