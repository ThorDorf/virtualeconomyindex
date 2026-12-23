namespace VirtualEconomyIndex.Web.Pages.Games.PatienceBoard;

/// <summary>The model of <c>_PatienceBoard.cshtml</c>.</summary>
/// <param name="Items">The item where waiting saves the largest share first.</param>
/// <param name="First">The item the sentence is about at first.</param>
/// <param name="Tint">The value of <c>data-item-tint</c>.</param>
public sealed record PatienceBoardModel(IReadOnlyList<PatienceBoardItem> Items, PatienceBoardItem First, string Tint);

/// <summary>One item with its two prices, as printed.</summary>
/// <param name="Name">The name of the item.</param>
/// <param name="Path">The item page.</param>
/// <param name="NowText">What one piece costs now.</param>
/// <param name="OrderText">What the best buy order pays for one piece.</param>
/// <param name="SavingText">The difference.</param>
/// <param name="ShareText">The difference as a share of the price now, such as "3.3%".</param>
/// <param name="BarWidth">The share compared with the largest on the board, 1 to 100.</param>
public sealed record PatienceBoardItem(string Name, string Path, string NowText, string OrderText, string SavingText, string ShareText, int BarWidth);
