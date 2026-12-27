namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>What the runes of a spell cost.</summary>
/// <param name="Name">The spell.</param>
/// <param name="Months">The cost of one cast in each month, oldest first.</param>
/// <param name="Now">The cost of one cast in the last month.</param>
/// <param name="YearAgo">The cost of one cast in the same month a year earlier.</param>
public sealed record SpellCost(string Name, IReadOnlyList<(DateOnly Month, decimal Cost)> Months, decimal Now, decimal YearAgo)
{
    public decimal ChangePercent => ((Now / YearAgo) - 1m) * 100m;
}
