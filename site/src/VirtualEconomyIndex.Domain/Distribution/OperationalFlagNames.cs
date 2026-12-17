namespace VirtualEconomyIndex.Domain.Distribution;

/// <summary>The names of the rows of <c>operational_flags</c> (data model section 2.6).</summary>
public static class OperationalFlagNames
{
    /// <summary>Set by <c>/pause</c> and cleared by <c>/resume</c>; checked before every send.</summary>
    public const string DistributionPaused = "DistributionPaused";
}
