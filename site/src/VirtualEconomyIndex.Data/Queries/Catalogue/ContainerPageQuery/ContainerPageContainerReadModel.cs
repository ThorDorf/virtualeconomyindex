using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The container and its tradable item. <see cref="AttributesJson"/> is the container's game-specific JSON column, returned
/// as its string; name, slug, image, release date and status are those of the item.
/// </summary>
public sealed record ContainerPageContainerReadModel(
    int Identifier,
    ContainerType ContainerType,
    string? AttributesJson,
    int ItemIdentifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName,
    DateOnly? ReleasedOn,
    ItemStatus Status);
