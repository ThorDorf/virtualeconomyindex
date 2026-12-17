namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>api_usage_counters</c> table (data model section 2.5 or 2.6).</summary>
public sealed class ApiUsageCounter
{
    public long ApiKeyIdentifier { get; set; }

    public DateOnly UsageDate { get; set; }

    public long RequestCount { get; set; }

    public long RejectedCount { get; set; }
}
