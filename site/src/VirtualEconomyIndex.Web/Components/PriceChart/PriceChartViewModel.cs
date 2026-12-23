using VirtualEconomyIndex.Web.Components.DataTable;
using ChartRenderingResult = VirtualEconomyIndex.Web.Components.ChartRendering.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.PriceChart;

/// <summary>
/// The values the PriceChart markup is written from; every value is resolved by <see cref="PriceChartViewComponent"/>.
/// <c>GridLinePositions</c> holds the <c>y1</c> and <c>y2</c> of each horizontal grid line in the <c>viewBox</c>, one per value tick.
/// </summary>
public sealed record PriceChartViewModel(
    string Title,
    string Summary,
    string? SeriesUrl,
    string RangeNavigationLabel,
    string PlusText,
    IReadOnlyList<PriceChartRangeLinkModel> RangeLinks,
    bool IsEmpty,
    string EmptyTitle,
    string EmptyText,
    ChartRenderingResult Rendering,
    IReadOnlyList<string> GridLinePositions,
    string DataSummaryText,
    string DataCaption,
    bool TableOnly,
    bool DataTableOpen,
    IReadOnlyList<ColumnDefinition> DataColumns,
    IReadOnlyList<DataTableRow> DataRows);
