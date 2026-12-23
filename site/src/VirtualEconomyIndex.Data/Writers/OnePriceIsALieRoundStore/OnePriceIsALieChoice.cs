#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>One of the items of a question.</summary>
/// <param name="Item">The item with its true price on the day the round was drawn.</param>
/// <param name="GameName">The name of its game.</param>
/// <param name="CurrencyCode">The currency of the game when its prices are in that, else null.</param>
/// <param name="ShownPrice">The price the question shows.</param>
/// <param name="VoteCount">How often visitors took it for the lie.</param>
public sealed record OnePriceIsALieChoice(HigherOrLowerItemReadModel Item, string GameName, string? CurrencyCode, decimal ShownPrice, int VoteCount)
{
    public bool IsLie => ShownPrice != Item.ClosePrice;
}
