#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>A release page: the update, what it released with prices, and the market effect since (data model section 7, row <c>UpdatePage</c>).</summary>
public interface IUpdatePageQuery
{
    /// <summary>
    /// Returns the page of the update <paramref name="updateSlug"/> of the game <paramref name="gameSlug"/>. Returns <c>null</c>
    /// unless the game and the update exist and the update has status <c>Published</c>.
    /// </summary>
    Task<UpdatePageReadModel?> GetAsync(string gameSlug, string updateSlug, CancellationToken cancellationToken);
}
