using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// The <c>Data</c> configuration section (architecture section 8). The limit stays well under the 65,535 parameters
/// of one MySQL statement (five parameters per row).
/// </summary>
public sealed class PriceObservationWriterOptions
{
    public const string SectionName = "Data";

    /// <summary>Rows per multi-row <c>INSERT</c> statement (TECH-3).</summary>
    [Range(1, 10000)]
    public int BulkInsertRowsPerStatement { get; set; } = 1000;
}
