using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>The "Constituents" section: what the partial <c>_Constituents.cshtml</c> prints. The rows after <paramref name="OpenCount"/> are folded.</summary>
public sealed record IndexPageConstituentsModel(
    string Heading,
    string Caption,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<IndexPageConstituentRow> Rows,
    int OpenCount);
