namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The sort orders of the container list. Containers without a value for the sorted figure come last.</summary>
public enum ContainerListSort
{
    /// <summary>Release date of the container, newest first (the default).</summary>
    ReleasedOnDescending = 0,
    NameAscending,
    PriceDescending,
    ReturnRatioDescending,
}
