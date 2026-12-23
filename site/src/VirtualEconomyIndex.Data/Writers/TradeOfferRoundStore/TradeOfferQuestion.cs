#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>An item on one side of an offer.</summary>
/// <param name="Item">The item with its price on the day the round was drawn.</param>
/// <param name="GameName">The name of its game.</param>
public sealed record TradeOfferEntry(HigherOrLowerItemReadModel Item, string GameName);

/// <summary>One of the two sides of an offer.</summary>
/// <param name="Items">Its items, the dearest first.</param>
/// <param name="VoteCount">How often visitors chose it.</param>
public sealed record TradeOfferSide(IReadOnlyList<TradeOfferEntry> Items, int VoteCount)
{
    public decimal Value => Items.Sum(entry => entry.Item.ClosePrice);
}

/// <summary>One offer of a stored round.</summary>
/// <param name="Given">What the player would give away.</param>
/// <param name="Received">What the player would get for it.</param>
public sealed record TradeOfferQuestion(TradeOfferSide Given, TradeOfferSide Received)
{
    /// <summary>What the player wins by accepting; below zero for a bad offer.</summary>
    public decimal Gain => Received.Value - Given.Value;
}
