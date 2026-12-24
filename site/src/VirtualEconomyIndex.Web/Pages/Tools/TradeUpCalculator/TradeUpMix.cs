namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>A contract the page may recommend: a few skins with their counts, together ten.</summary>
/// <param name="Parts">The skins.</param>
/// <param name="ReturnPercent">The average return.</param>
public sealed record TradeUpMix(IReadOnlyList<TradeUpMixPart> Parts, decimal ReturnPercent);

/// <summary>One skin of a <see cref="TradeUpMix"/>.</summary>
/// <param name="Offer">The skin with its float.</param>
/// <param name="Count">How many of it go in.</param>
public sealed record TradeUpMixPart(TradeUpOffer Offer, int Count);
