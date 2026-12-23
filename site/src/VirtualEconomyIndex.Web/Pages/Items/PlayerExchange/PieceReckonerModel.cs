using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

/// <summary>The model of <c>_PieceReckoner.cshtml</c>: a few amounts for one piece, which a slider multiplies.</summary>
/// <param name="Heading">The heading of the section.</param>
/// <param name="MaximumPieces">Where the slider ends.</param>
/// <param name="LimitText">What the end of the slider means, or null when it means nothing.</param>
/// <param name="Lines">The amounts, the one a player asks for first on top.</param>
/// <param name="FrontActions">The buttons of the first screen.</param>
public sealed record PieceReckonerModel(
    string Heading,
    int MaximumPieces,
    string? LimitText,
    IReadOnlyList<PieceReckonerLine> Lines,
    IReadOnlyList<ItemFrontAction> FrontActions) : IItemFrontActions
{
    public const string HeadingIdentifier = "piece-reckoner-heading";
}

/// <summary>One amount.</summary>
/// <param name="Label">What it is.</param>
/// <param name="Amount">The amount for one piece.</param>
/// <param name="Text">The amount as printed.</param>
/// <param name="Note">Where it comes from.</param>
/// <param name="Format">How the script prints a multiple of it.</param>
/// <param name="IsProfit">True for an amount with a sign, green above zero and red below.</param>
public sealed record PieceReckonerLine(string Label, decimal Amount, string Text, string? Note, StageNumberFormat Format, bool IsProfit = false);
