using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>Everything the view of the index page prints, already formatted.</summary>
/// <param name="Name">The name of the index.</param>
/// <param name="ValueText">The current value, or the last daily close, or null when the index has neither.</param>
/// <param name="CloseText">The sentence with the last daily close and its date, or null before the first close.</param>
/// <param name="Unit">Points, or dollars for the market capitalisation index.</param>
/// <param name="Chart">The series of the chart.</param>
/// <param name="BaseStatement">The base value and date, for the footer of the chart.</param>
/// <param name="MethodologyPath">The methodology page of the index.</param>
/// <param name="Tiles">The statistic tiles.</param>
/// <param name="Constituents">The constituents table, or null when the index has no constituents.</param>
/// <param name="MethodologySummary">About 100 words on how the index is calculated.</param>
/// <param name="CitationText">The text to quote, or null before the first close.</param>
/// <param name="DownloadUrl">The CSV of the daily closes, or null while the data interface is switched off.</param>
/// <param name="OtherIndexes">The other live indexes.</param>
/// <param name="Sections">The hosted sections.</param>
public sealed record IndexPageBodyModel(
    string Name,
    string? ValueText,
    string? CloseText,
    ChartUnit Unit,
    IndexChartData Chart,
    string BaseStatement,
    string MethodologyPath,
    IReadOnlyList<IndexPageTile> Tiles,
    IndexPageConstituentsModel? Constituents,
    string MethodologySummary,
    string? CitationText,
    string? DownloadUrl,
    IReadOnlyList<IndexPageLink> OtherIndexes,
    IReadOnlyList<RenderedPageSection> Sections);
