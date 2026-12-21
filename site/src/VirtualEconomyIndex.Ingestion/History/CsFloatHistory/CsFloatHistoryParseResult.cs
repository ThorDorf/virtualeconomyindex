using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

/// <summary>The daily points of one response and the number of rows that were skipped.</summary>
public sealed record CsFloatHistoryParseResult(IReadOnlyList<SourceDailyPoint> Points, int SkippedRowCount);
