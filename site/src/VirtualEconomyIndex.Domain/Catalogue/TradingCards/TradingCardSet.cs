#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Every card of one set of a card game with its price, also the cheap ones that have no page of their own. The set is a category.</summary>
public sealed class TradingCardSet
{
    public int CategoryIdentifier { get; set; }

    /// <summary>The cards as a JSON list of <see cref="TradingCardSetCard"/>, by number.</summary>
    public string Cards { get; set; } = string.Empty;

    /// <summary>The day the set came out.</summary>
    public DateOnly ReleasedOn { get; set; }

    /// <summary>What every version of every card costs together, such as the reverse holos beside the plain cards, in United States dollars.</summary>
    public decimal EveryVersionPrice { get; set; }

    /// <summary>The number of versions with a price.</summary>
    public int VersionCount { get; set; }

    /// <summary>The number of cards in <see cref="Cards"/>.</summary>
    public int CardCount { get; set; }

    /// <summary>What the cards cost together, each in its plain version, in United States dollars.</summary>
    public decimal TotalPrice { get; set; }

    /// <summary>The product identifier at TCGplayer of the most valuable card, or 0 when no card has a price.</summary>
    public int TopProductIdentifier { get; set; }

    /// <summary>When the prices were read from the source.</summary>
    public DateTime PricedAtUtc { get; set; }
}

/// <summary>One card of a set: one printed number, in its plain version.</summary>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="Name">The name printed on the card.</param>
/// <param name="Number">The number printed on the card, such as <c>215/203</c>.</param>
/// <param name="Price">Its price in United States dollars, or null when it has none today.</param>
public sealed record TradingCardSetCard(int ProductIdentifier, string Name, string Number, decimal? Price);
