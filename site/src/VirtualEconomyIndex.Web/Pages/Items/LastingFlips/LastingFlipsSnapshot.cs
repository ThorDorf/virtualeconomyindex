using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>The flips of the 24 hours that ended at <paramref name="EndUtc"/>.</summary>
/// <param name="EndUtc">The end of the newest finished hour.</param>
/// <param name="ByPagePath">Every item with enough hours, by the path of its page.</param>
/// <param name="Listed">The items whose profit held, the most profit on one buy limit first.</param>
public sealed record LastingFlipsSnapshot(DateTime EndUtc, IReadOnlyDictionary<string, FlipRecord> ByPagePath, IReadOnlyList<LastingFlip> Listed);

/// <summary>An item whose flip kept its profit.</summary>
public sealed record LastingFlip(string Name, string PagePath, FlipRecord Record, decimal Profit, int BuyLimit)
{
    /// <summary>The picture of the item, or null.</summary>
    public string? ImageKey { get; init; }

    public decimal ProfitPerBuyLimit => Profit * BuyLimit;
}
