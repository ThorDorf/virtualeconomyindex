using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>The section <c>ConnectorPolling</c>, shared by every <see cref="ConnectorPollingJob"/> (fragment <c>Worker.ConnectorPollingJob.json</c>).</summary>
public sealed class ConnectorPollingOptions
{
    public const string SectionName = "ConnectorPolling";

    /// <summary>The slug of the game a connector is polled for (<c>games.slug</c>) when <see cref="GameSlugs"/> does not name it.</summary>
    [Required]
    public string DefaultGameSlug { get; set; } = "cs2";

    /// <summary>The game of a connector that serves another game than the default one, by connector name. Its fragment sets it.</summary>
    public IDictionary<string, string> GameSlugs { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>How many unmatched market hash names one log line carries.</summary>
    [Range(0, 1000)]
    public int UnmatchedNamesLogged { get; set; } = 20;

    /// <summary>
    /// Seconds a step must have left before its deadline to apply a prepared snapshot in the same step (architecture
    /// section 5.2, decision DATA-9); with less time left the snapshot is applied at the next step.
    /// </summary>
    [Range(0, 600)]
    public int MinimumSnapshotApplySeconds { get; set; } = 20;
}
