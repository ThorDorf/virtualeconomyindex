using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>
/// Whether a price may stand behind a contract the page recommends by itself: several marketplaces agree on it and it is fresh.
/// One odd listing is enough to turn a losing contract into a "good" one.
/// </summary>
public sealed record TradeUpPriceCheck(int MinimumMarketplaces, decimal MaximumSpreadPercent, DateTime OldestCalculatedAtUtc)
{
    public bool IsConfirmed(PriceReadModel? price, TradeUpPriceEvidence? evidence) =>
        price is not null
        && price.ObservedAtUtc >= OldestCalculatedAtUtc
        && evidence is { LowestPrice: > 0m and var lowest, HighestPrice: { } highest }
        && evidence.MarketplaceCount >= MinimumMarketplaces
        && (highest - lowest) * 100m <= lowest * MaximumSpreadPercent;

    /// <summary>Whether every result that can come out has a confirmed price.</summary>
    public bool IsConfirmed(TradeUpResult result, IReadOnlyCollection<TradeUpContractCandidateReadModel> candidates, bool isStatTrak)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.UnpricedOutcomeCount == 0 && result.Outcomes.All(outcome => candidates
            .Where(candidate => candidate.ItemSlug == outcome.ItemKey)
            .SelectMany(candidate => candidate.Variants)
            .Any(variant => variant.IsStatTrak == isStatTrak && (WearBand?)variant.Exterior == outcome.WearBand && IsConfirmed(variant.ReferencePrice, variant.Evidence)));
    }
}
