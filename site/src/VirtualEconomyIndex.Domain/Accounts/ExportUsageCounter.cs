namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>export_usage_counters</c> table (data model section 2.5 or 2.6).</summary>
public sealed class ExportUsageCounter
{
    public long UserIdentifier { get; set; }

    public DateOnly UsageDate { get; set; }

    public int CsvExportCount { get; set; }

    public int BulkExportCount { get; set; }
}
