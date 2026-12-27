namespace VirtualEconomyIndex.Web.Pages.SealedBoxes.List;

/// <summary>The model of <c>_SealedBoxTable.cshtml</c>.</summary>
public sealed record SealedBoxTable(string Caption, string ChangeHeading, IReadOnlyList<SealedBoxRow> Rows, bool HasShopPrices = true);
