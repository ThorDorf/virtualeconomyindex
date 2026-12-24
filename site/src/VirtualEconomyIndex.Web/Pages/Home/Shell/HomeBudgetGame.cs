namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>What a sum of money buys in one game.</summary>
/// <param name="Name">The name of the game.</param>
/// <param name="Items">Items from the cheapest to the dearest.</param>
public sealed record HomeBudgetGame(string Name, IReadOnlyList<HomeBudgetItem> Items);

/// <summary>One item money buys. <paramref name="Count"/> is how many of it the sum buys at the start; 0 while another item is shown.</summary>
public sealed record HomeBudgetItem(string Name, string Path, string ImageKey, decimal Price, string PriceText, int Count);
