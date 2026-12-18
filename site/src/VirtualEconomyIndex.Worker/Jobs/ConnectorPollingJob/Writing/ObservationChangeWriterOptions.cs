using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>Section <c>Ingestion</c> of the configuration (architecture section 8).</summary>
public sealed class ObservationChangeWriterOptions
{
    public const string SectionName = "Ingestion";

    /// <summary>
    /// Ingestion outlier rule of PROD-4: an observation above the variant's reference price times this factor, or below the
    /// reference price divided by it, is rejected. A price exactly this many times away is accepted.
    /// </summary>
    [Range(1.01, 1000)]
    public decimal OutlierRejectionFactor { get; set; } = 10m;

    /// <summary>How many rejected observations of one poll are logged one by one (architecture section 5.2: the first 20).</summary>
    [Range(0, 1000)]
    public int RejectedObservationsLogged { get; set; } = 20;
}
