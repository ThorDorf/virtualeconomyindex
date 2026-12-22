using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>A data table inside an editorial page, with the sentence that names its source and date.</summary>
public sealed record TableBlockViewModel(
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<DataTableRow> Rows,
    string SourceNote);
