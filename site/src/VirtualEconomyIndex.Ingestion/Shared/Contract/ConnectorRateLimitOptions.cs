using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Shared;

public sealed class ConnectorRateLimitOptions
{
    [Range(1, int.MaxValue)]
    public int TokenLimit { get; set; }

    [Range(1, int.MaxValue)]
    public int TokensPerPeriod { get; set; }

    [Range(1, int.MaxValue)]
    public int PeriodSeconds { get; set; }
}
