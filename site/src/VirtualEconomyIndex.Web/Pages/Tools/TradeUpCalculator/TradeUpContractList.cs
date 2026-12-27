using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>The contracts listed below the calculator, the best first.</summary>
public sealed record TradeUpContractList(IReadOnlyList<TradeUpListedContract> Contracts);

/// <summary>One contract of a list, full of one skin.</summary>
/// <param name="Offer">The skin and what the contract costs and returns.</param>
/// <param name="Results">What can come out, the most valuable first.</param>
/// <param name="Url">Opens it in the calculator.</param>
public sealed record TradeUpListedContract(TradeUpOffer Offer, IReadOnlyList<TradeUpOfferResult> Results, string Url)
{
    /// <summary>The kinds of knife or gloves among the results, such as "Bayonet" and "Karambit".</summary>
    public IReadOnlyList<string> ResultKinds { get; } =
        [.. Results.Select(result => ToolItemName.Shown(result.Name).Split(" | ")[0]).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Whether gloves come out: a case has gloves or knives, never both.</summary>
    public bool IsForGloves => ResultKinds.Any(kind => kind.EndsWith("Gloves", StringComparison.Ordinal));
}
