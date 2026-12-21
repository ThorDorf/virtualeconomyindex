namespace VirtualEconomyIndex.Domain.SourceHistory;

/// <summary>
/// Whether a day of <c>reference_price_daily</c> comes from our own archive or from a backcast built from imported
/// history (decision DATA-10), stored by name.
/// </summary>
public enum HistoryBasis
{
    Archive,
    Backcast,
}
