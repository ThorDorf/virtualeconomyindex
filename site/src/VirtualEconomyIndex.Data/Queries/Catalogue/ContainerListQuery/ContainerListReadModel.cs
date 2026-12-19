namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A page of the container list. <see cref="TotalCount"/> counts all pages.</summary>
public sealed record ContainerListReadModel(
    ContainerListGameReadModel Game,
    IReadOnlyList<ContainerListContainerReadModel> Containers,
    int TotalCount);
