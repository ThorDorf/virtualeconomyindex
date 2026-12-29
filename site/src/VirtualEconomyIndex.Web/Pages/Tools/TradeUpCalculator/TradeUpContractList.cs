using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>The contracts listed below the calculator, the best first.</summary>
public sealed record TradeUpContractList(IReadOnlyList<TradeUpListedContract> Contracts);

/// <summary>One contract of a list, full of one skin.</summary>
/// <param name="Offer">The skin and what the contract costs and returns.</param>
/// <param name="Results">What can come out, the most valuable first.</param>
/// <param name="Url">Opens it in the calculator.</param>
public sealed record TradeUpListedContract(TradeUpOffer Offer, IReadOnlyList<TradeUpOfferResult> Results, string Url);
