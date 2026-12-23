namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The "What does your budget buy?" row of a game hub.</summary>
/// <param name="Heading">The heading without a chosen price.</param>
/// <param name="HeadingWithPrice">The heading of the script; {0} is the price in the middle.</param>
/// <param name="Items">The items from the cheapest to the most expensive.</param>
/// <param name="QuickChoices">Links to an item of the row; empty for a game without quick choices.</param>
public sealed record BudgetRow(
    string Heading,
    string HeadingWithPrice,
    IReadOnlyList<BudgetItem> Items,
    IReadOnlyList<BudgetQuickChoice> QuickChoices);

/// <summary>A round sum of money and the position of the item that costs about as much.</summary>
public sealed record BudgetQuickChoice(string PriceText, int Position);
