using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>The "Constituents" section: what the partial <c>_Constituents.cshtml</c> prints.</summary>
public sealed record IndexPageConstituentsModel(
    string Heading,
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<IndexPageConstituentRow> Rows);
