namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>A container to value: the daily reference closes of the container and of its key (null for a container that opens without a key), and the share of its contents that has a price.</summary>
internal sealed record SampleContainerPlan(
    int ContainerIdentifier,
    IReadOnlyList<decimal> ContainerDailyCloses,
    IReadOnlyList<decimal>? KeyDailyCloses,
    decimal PricedContentShare,
    decimal? PinnedExpectedValue);
