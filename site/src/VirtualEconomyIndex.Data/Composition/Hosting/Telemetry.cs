using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>
/// The one <see cref="System.Diagnostics.ActivitySource"/> and <see cref="System.Diagnostics.Metrics.Meter"/> of the site,
/// both named <c>VirtualEconomyIndex</c>. Jobs and connectors (workstream ING) start activities and record measurements
/// here; nothing exports them yet (decision MIN-6).
/// </summary>
public static class Telemetry
{
    public const string SourceName = "VirtualEconomyIndex";

    public static ActivitySource ActivitySource { get; } = new(SourceName);

    public static Meter Meter { get; } = new(SourceName);
}
