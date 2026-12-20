using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One row of a <see cref="DataTableViewComponent"/> table: the cells by column key, already rendered.</summary>
/// <param name="Cells">The cell content by <see cref="ColumnDefinition.Key"/>; a missing key prints an empty cell.</param>
/// <param name="Stale">True when the row's data is stale: the row is muted (design document section 4.0).</param>
public sealed record DataTableRow(IReadOnlyDictionary<string, IHtmlContent> Cells, bool Stale = false);
