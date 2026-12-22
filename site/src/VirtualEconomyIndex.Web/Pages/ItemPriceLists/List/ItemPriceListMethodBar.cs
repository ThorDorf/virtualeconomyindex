namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>What the highest level costs with one training method.</summary>
/// <param name="Name">The method.</param>
/// <param name="CostText">The cost with its cheapest item that is traded enough.</param>
/// <param name="Note">The item, and how many of it.</param>
/// <param name="LengthPercent">The cost as a share of the most expensive method, 0 to 100.</param>
/// <param name="Cost">The cost as a number; below zero when the method earns gold.</param>
public sealed record ItemPriceListMethodBar(string Name, string CostText, string Note, int LengthPercent, decimal Cost);
