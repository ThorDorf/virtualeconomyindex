#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>Items of one category, the best known first; <see cref="CategoryName"/> is null for items without a category.</summary>
public sealed record SearchNeighboursReadModel(string? CategoryName, IReadOnlyList<SearchNeighbourReadModel> Items)
{
    public static SearchNeighboursReadModel Empty { get; } = new(null, []);
}
