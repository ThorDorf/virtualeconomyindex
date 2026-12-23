namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// One question of the game "This or that": two items for nearly the same money, with what both cost and how often both were
/// sold when the round was drawn. It is stored, so a round stays the same for everybody whoever opens its link later.
/// </summary>
public sealed class ThisOrThatPair
{
    /// <summary>The day of the round and its number on that day, such as 2026122301.</summary>
    public int RoundIdentifier { get; set; }

    /// <summary>The place of the question in the round, from 0.</summary>
    public short Position { get; set; }

    public int FirstVariantIdentifier { get; set; }
    public int SecondVariantIdentifier { get; set; }
    public decimal FirstPrice { get; set; }
    public decimal SecondPrice { get; set; }
    public int FirstSaleCount { get; set; }
    public int SecondSaleCount { get; set; }

    /// <summary>The last day whose sales are counted.</summary>
    public DateOnly SalesUntil { get; set; }

    /// <summary>How often visitors chose the first item. A vote says nothing about who gave it.</summary>
    public int FirstVoteCount { get; set; }

    /// <summary>How often visitors chose the second item.</summary>
    public int SecondVoteCount { get; set; }
}
