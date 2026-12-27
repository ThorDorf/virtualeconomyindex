namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// One item on one side of an offer in the game "Trade offer", with its price when the round was drawn. It is stored, so a
/// round stays the same for everybody whoever opens its link later.
/// </summary>
public sealed class TradeOfferItem
{
    /// <summary>The day of the round and its number on that day, such as 2026122301.</summary>
    public int RoundIdentifier { get; set; }

    /// <summary>The place of the offer in the round, from 0.</summary>
    public short Position { get; set; }

    /// <summary>Whether the player would get the item; otherwise the player would give it away.</summary>
    public bool IsReceived { get; set; }

    /// <summary>The place of the item on its side, from 0.</summary>
    public short Slot { get; set; }

    public int VariantIdentifier { get; set; }
    public decimal Price { get; set; }

    /// <summary>
    /// How often visitors chose this side: accepted the offer for what they get, declined it for what they give. Counted on
    /// the first item of the side only. A vote says nothing about who gave it.
    /// </summary>
    public int VoteCount { get; set; }
}
