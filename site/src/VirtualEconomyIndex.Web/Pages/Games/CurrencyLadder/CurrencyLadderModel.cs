namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>The model of <c>_CurrencyLadder.cshtml</c>.</summary>
/// <param name="Rungs">The most valuable first.</param>
/// <param name="Upper">The more valuable of the two compared at first.</param>
/// <param name="Lower">The other one.</param>
/// <param name="AmountText">How many <paramref name="Lower"/> one <paramref name="Upper"/> is worth.</param>
/// <param name="Tint">The value of <c>data-item-tint</c>.</param>
/// <param name="ExchangePath">The page that turns any currency into any other.</param>
public sealed record CurrencyLadderModel(
    IReadOnlyList<CurrencyLadderRung> Rungs,
    CurrencyLadderRung Upper,
    CurrencyLadderRung Lower,
    string AmountText,
    string Tint,
    string ExchangePath);

/// <summary>One currency on the ladder.</summary>
/// <param name="Name">The name of one.</param>
/// <param name="Plural">The name of several.</param>
/// <param name="Path">The item page, or null for the currency the prices are in.</param>
/// <param name="Price">The price in the currency of the game.</param>
/// <param name="PriceValue">The price as an invariant number, for the script.</param>
/// <param name="PriceText">The price as printed.</param>
/// <param name="Gap">The distance to the rung above on a logarithmic scale, 0 to <see cref="CurrencyLadderSection.MaximumGap"/>.</param>
public sealed record CurrencyLadderRung(string Name, string Plural, string? Path, decimal Price, string PriceValue, string PriceText, int Gap);
