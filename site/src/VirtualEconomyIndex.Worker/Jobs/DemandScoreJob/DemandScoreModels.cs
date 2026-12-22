namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>
/// What the store read for one variant: its own trading volume, listing count and median price, and the facts of its item.
/// <see cref="ContainerIdentifier"/> is set when the item is a container (case, capsule, ...), whose variants have no item or
/// variant page of their own.
/// </summary>
public sealed record DemandScoreVariantInput(
    int VariantIdentifier,
    int ItemIdentifier,
    int? DefaultVariantIdentifier,
    int? ContainerIdentifier,
    DateOnly? ReleasedOn,
    decimal TradingVolume,
    decimal ListingCount,
    decimal MedianPrice);

/// <summary>The inputs of one game. <see cref="UsedObservationProxy"/> is true when no marketplace reported any sale.</summary>
public sealed record DemandScoreGameInputs(IReadOnlyList<DemandScoreVariantInput> Variants, bool UsedObservationProxy);

/// <summary>The score and release priority of one page row.</summary>
public sealed record DemandScoreRow(string PageType, int EntityIdentifier, decimal Score, int ReleasePriority);

/// <summary>The scores of one game and the figures the job logs.</summary>
public sealed record DemandScoreGameResult(
    IReadOnlyList<DemandScoreRow> Rows,
    int PagesWithoutVolumeData,
    decimal ScoreAtMedian,
    decimal ScoreAtNinetiethPercentile);
