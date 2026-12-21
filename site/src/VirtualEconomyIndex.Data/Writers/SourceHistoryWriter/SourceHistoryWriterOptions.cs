using System.ComponentModel.DataAnnotations;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>The <c>Data</c> configuration section (architecture section 8); the limit stays well under 65,535 parameters per statement.</summary>
public sealed class SourceHistoryWriterOptions
{
    public const string SectionName = "Data";

    /// <summary>Rows per multi-row statement (TECH-3).</summary>
    [Range(1, 5000)]
    public int BulkInsertRowsPerStatement { get; set; } = 1000;
}
