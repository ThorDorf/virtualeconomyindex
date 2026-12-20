using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One row of a <see cref="DataTableViewComponent"/>.</summary>
/// <param name="Cells">The markup of each cell, by <see cref="ColumnDefinition.Key"/>. A missing key prints the missing value.</param>
/// <param name="Stale">True when the row's data is stale: the row is muted and carries <c>data-state="stale"</c>.</param>
public sealed record DataTableRow(IReadOnlyDictionary<string, IHtmlContent> Cells, bool Stale = false);
