#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The items of a game that people who have never played it like to look at. They are chosen by hand: the dearest by price are often doubtful prices.</summary>
public interface IFamousItemsQuery
{
    /// <summary>The chosen items that have a price and a page, the dearest first; empty for a game without a list.</summary>
    Task<IReadOnlyList<FamousItemReadModel>> GetAsync(string gameSlug, CancellationToken cancellationToken);
}

/// <summary>A famous item with its price in the currency of its game.</summary>
public sealed record FamousItemReadModel(string Name, string Slug, string? ImageSourceUrl, decimal Price);
