namespace VirtualEconomyIndex.Domain.Site;

public enum PruneReason
{
    FailedDataQuality,
    NotIndexedWithoutImpressions,
    IndexedWithoutClicks,
}
