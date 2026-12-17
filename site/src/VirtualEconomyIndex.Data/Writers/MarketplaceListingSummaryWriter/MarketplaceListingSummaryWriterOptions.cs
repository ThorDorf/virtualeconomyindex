using System.ComponentModel.DataAnnotations;

#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>Section <c>Data</c> of the configuration (architecture section 10): the bulk statement size.</summary>
public sealed class MarketplaceListingSummaryWriterOptions
{
    public const string SectionName = "Data";

    /// <summary>Rows per multi-row <c>INSERT</c> statement (TECH-3); 1,000 unless configured lower.</summary>
    [Range(1, 1000)]
    public int BulkInsertRowsPerStatement { get; set; } = 1000;
}
