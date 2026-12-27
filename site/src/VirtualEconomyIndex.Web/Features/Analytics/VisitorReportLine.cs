using System.Globalization;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>One line of a list of the visitor report.</summary>
/// <param name="Name">What is counted.</param>
/// <param name="Count">How often.</param>
/// <param name="Note">The smaller words below, or null.</param>
/// <param name="Path">The page the name leads to, or null.</param>
/// <param name="ImageKey">The picture, or null.</param>
public sealed record VisitorReportLine(string Name, long Count, string? Note = null, string? Path = null, string? ImageKey = null)
{
    /// <summary>The number as it is shown.</summary>
    public string Value { get; init; } = Count.ToString("N0", CultureInfo.InvariantCulture);
}
