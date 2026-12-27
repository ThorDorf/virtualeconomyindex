#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Search;

/// <summary>A search from a page of one game.</summary>
public static class SearchQueryExtensions
{
    /// <summary>The matches in <paramref name="gameSlug"/>; those in every game when it is null or has none.</summary>
    public static async Task<IReadOnlyList<SearchResultReadModel>> GetOfGameFirstAsync(
        this ISearchQuery searchQuery, string text, string? gameSlug, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(searchQuery);
        if (!string.IsNullOrEmpty(gameSlug) && (await searchQuery.GetAsync(text, gameSlug, null, limit, cancellationToken)).Results is { Count: > 0 } ofGame)
        {
            return ofGame;
        }

        return (await searchQuery.GetAsync(text, null, null, limit, cancellationToken)).Results;
    }
}
