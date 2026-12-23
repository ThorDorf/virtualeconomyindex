namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// One of the four items of a question of the game "One price is a lie", with its true price when the round was drawn and the
/// price the question shows. Both are the same except for the one lie. It is stored, so a round stays the same for everybody.
/// </summary>
public sealed class OnePriceIsALieItem
{
    /// <summary>The day of the round and its number on that day, such as 2026122301.</summary>
    public int RoundIdentifier { get; set; }

    /// <summary>The place of the question in the round, from 0.</summary>
    public short Position { get; set; }

    /// <summary>The place of the item in the question, from 0.</summary>
    public short Slot { get; set; }

    public int VariantIdentifier { get; set; }
    public decimal Price { get; set; }
    public decimal ShownPrice { get; set; }

    /// <summary>How often visitors took this price for the lie. A vote says nothing about who gave it.</summary>
    public int VoteCount { get; set; }
}
