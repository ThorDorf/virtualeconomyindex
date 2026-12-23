namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// One item of the "What does your budget buy?" row, which runs from the cheapest to the most expensive. Without a picture the
/// price stands in its place, on a ground of the colour <paramref name="Tint"/>.
/// </summary>
public sealed record BudgetItem(string Name, string Path, string? ImageKey, string PriceText, bool IsStart, string Tint, string? Version = null);
