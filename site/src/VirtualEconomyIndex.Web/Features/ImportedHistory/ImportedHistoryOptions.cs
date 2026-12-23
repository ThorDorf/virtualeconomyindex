using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.ImportedHistory;

/// <summary>The <c>ImportedHistory</c> configuration section, with its defaults in <c>Configuration/Web.ImportedHistory.json</c>.</summary>
public sealed class ImportedHistoryOptions
{
    public const string SectionName = "ImportedHistory";

    /// <summary>
    /// The sources that let us show their older prices on our own pages only, with a link to them, by game slug. Their days are left out
    /// of everything that hands prices on: frames for other sites, share pictures and the chart data.
    /// </summary>
    public IDictionary<string, ImportedHistoryCredit> OwnPagesOnly { get; } = new Dictionary<string, ImportedHistoryCredit>(StringComparer.Ordinal);
}

/// <summary>Whom a game's older prices come from.</summary>
public sealed class ImportedHistoryCredit
{
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>The address the credit links to.</summary>
    [Required]
    [Url]
    public string Url { get; set; } = string.Empty;
}
