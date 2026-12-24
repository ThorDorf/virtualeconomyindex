using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport;

/// <summary>The texts about one released game, or about no single game when <see cref="Game"/> is null.</summary>
public sealed record GameGroup<TEntry>(GameListEntryReadModel? Game, IReadOnlyList<TEntry> Entries)
{
    /// <summary>The id of the section, for the links at the head of the page.</summary>
    public string Identifier => "game-" + (Game?.Slug ?? "all");
}

/// <summary>Sorts texts into groups by game for the overviews of articles and terms.</summary>
public static class GameGroups
{
    /// <summary>Whether a text may be linked: it is about no single game, or about one that is open.</summary>
    public static bool IsOpen(string? gameSlug, GameListReadModel games)
    {
        ArgumentNullException.ThrowIfNull(games);
        return gameSlug is null || games.Games.Any(game => string.Equals(game.Slug, gameSlug, StringComparison.Ordinal));
    }

    /// <summary>One group for each released game that has entries, in the order of the games, then the entries about no single game. Entries of a game that is not open yet are left out.</summary>
    public static IReadOnlyList<GameGroup<TEntry>> Create<TEntry>(IEnumerable<TEntry> entries, Func<TEntry, string?> gameSlug, GameListReadModel games)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(games);

        var entriesByGame = entries.ToLookup(gameSlug, StringComparer.Ordinal);
        return
        [
            .. games.Games
                .Select(game => new GameGroup<TEntry>(game, [.. entriesByGame[game.Slug]]))
                .Append(new GameGroup<TEntry>(null, [.. entriesByGame[null]]))
                .Where(group => group.Entries.Count > 0),
        ];
    }
}
