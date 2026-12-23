using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A container of the item with the inputs of its drop probability.</summary>
internal sealed class ItemPageContainerRow
{
    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public ContainerType ContainerType { get; init; }

    public bool IsPageServed { get; init; }

    public string? RarityName { get; init; }

    public bool IsSpecialItem { get; init; }

    public decimal? DropProbability { get; init; }

    public decimal? RarityProbability { get; init; }

    public int RarityItemCount { get; init; }
}
