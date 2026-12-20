namespace VirtualEconomyIndex.Web.Components.VariantSelector;

/// <summary>One body row of a variant table: its row header and its cells in column order.</summary>
/// <param name="Header">The row header text (a quality, or an exterior in the stacked table).</param>
/// <param name="Cells">The cells, one for each column header.</param>
public sealed record VariantSelectorRowModel(string Header, IReadOnlyList<VariantSelectorCellModel> Cells);
