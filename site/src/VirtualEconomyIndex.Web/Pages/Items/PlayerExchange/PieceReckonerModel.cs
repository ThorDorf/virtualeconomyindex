using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

namespace VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

/// <summary>The model of <c>_PieceReckoner.cshtml</c>: a few amounts for one piece, which a slider multiplies.</summary>
/// <param name="Heading">The heading of the section.</param>
/// <param name="MaximumPieces">Where the slider ends.</param>
/// <param name="LimitText">What the end of the slider means, or null when it means nothing.</param>
/// <param name="Lines">The amounts, the one a player asks for first on top.</param>
/// <param name="FrontFacts">The facts for the first screen.</param>
/// <param name="FlipRecord">Whether the profit of a flip held, or null when that is not known.</param>
public sealed record PieceReckonerModel(
    string Heading,
    int MaximumPieces,
    string? LimitText,
    IReadOnlyList<PieceReckonerLine> Lines,
    IReadOnlyList<ItemFrontFact> FrontFacts,
    FlipRecordContent? FlipRecord = null) : IItemFrontFacts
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

/// <summary>The last 24 hours of a flip.</summary>
/// <param name="Text">In how many of them it left a profit.</param>
/// <param name="Hours">The bars.</param>
/// <param name="EndText">The time at which they end.</param>
/// <param name="GapText">How many hours say nothing, or null when all do.</param>
/// <param name="ListUrl">The way to the flips that held.</param>
public sealed record FlipRecordContent(string Text, FlipHours Hours, string EndText, string? GapText, string? ListUrl);
