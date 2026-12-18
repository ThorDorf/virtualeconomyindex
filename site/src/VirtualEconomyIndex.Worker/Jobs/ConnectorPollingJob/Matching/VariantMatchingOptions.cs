using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

/// <summary>The matching keys of the <c>ConnectorPolling</c> section; the configuration fragment itself is written by the polling job task.</summary>
public sealed class VariantMatchingOptions
{
    public const string SectionName = "ConnectorPolling";

    /// <summary>How many unmatched market hash names one log line carries.</summary>
    [Range(0, 1000)]
    public int UnmatchedNamesLogged { get; set; } = 20;
}
