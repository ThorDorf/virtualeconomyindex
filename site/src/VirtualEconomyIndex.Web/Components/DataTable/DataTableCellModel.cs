using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One body or footer cell, ready to print.</summary>
/// <param name="Content">The markup of the cell.</param>
/// <param name="Numeric">True for a right-aligned column.</param>
/// <param name="Priority">1, 2 or 3.</param>
/// <param name="IsRowHeader">True for the first column: printed as <c>th scope="row"</c>.</param>
public sealed record DataTableCellModel(IHtmlContent Content, bool Numeric, int Priority, bool IsRowHeader);
