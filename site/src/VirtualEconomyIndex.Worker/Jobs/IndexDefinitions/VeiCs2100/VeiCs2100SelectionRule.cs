using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>
/// The selection rule of the VEI CS2 100 (product specification section 4.2). Candidates are the variants of weapon skins, knives
/// and gloves that are not Souvenir and that, within the last <c>WindowDays</c> days up to the as-of date, had a reference price
/// from at least <c>MinimumMarketplaces</c> marketplaces on at least <c>MinimumEligibleDays</c> days, whose newest close is at least
/// <c>MinimumPrice</c> and whose liquidity score is at least <c>MinimumLiquidityScore</c>. While the index has no constituents the
/// first-rebalance window and minimum apply. The weighting value is the median over the window of close price times total
/// quantity (the listed market capitalisation). One variant per item is kept, the one with the highest value, then the top
/// <c>ConstituentCount</c>. The rule reads only <c>marketplace_count</c> and never names a marketplace, so Steam is never required
/// (PROD-2). The weight cap (<c>MaximumWeightPercent</c>) is applied by the rebalance through the index weighting calculator.
/// </summary>
public sealed partial class VeiCs2100SelectionRule(
    IVeiCs2100Store store,
    IOptions<VeiCs2100RuleOptions> options,
    ILogger<VeiCs2100SelectionRule> logger) : IIndexSelectionRule
{
    /// <summary>The value of <c>SelectionRule</c> in the definition.</summary>
    public const string RuleName = "VeiCs2100";

    public string SelectionRuleName => RuleName;

    public async Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        IndexDefinitionOptions definition,
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var rule = options.Value;
        var isFirstRebalance = !await store.HasConstituentsAsync(indexIdentifier, cancellationToken).ConfigureAwait(false);
        var windowDays = isFirstRebalance ? rule.FirstRebalanceWindowDays : rule.WindowDays;
        var minimumEligibleDays = isFirstRebalance ? rule.FirstRebalanceMinimumEligibleDays : rule.MinimumEligibleDays;
        var firstDate = asOfDate.AddDays(1 - windowDays);

        var (variants, days) = await store
            .ReadAsync(definition.GameSlug ?? string.Empty, rule.ItemClassKeys, firstDate, asOfDate, cancellationToken)
            .ConfigureAwait(false);

        var daysByVariant = days.ToLookup(day => day.VariantIdentifier);
        var eligible = new List<(VeiCs2100Variant Variant, decimal Value)>();
        foreach (var variant in variants)
        {
            if (IsSouvenir(variant.AttributesJson)
                || variant.LiquidityScore is not { } liquidityScore
                || liquidityScore < rule.MinimumLiquidityScore)
            {
                continue;
            }

            var window = daysByVariant[variant.VariantIdentifier]
                .Where(day => day.PriceDate >= firstDate && day.PriceDate <= asOfDate)
                .ToList();
            if (window.Count(day => day.MarketplaceCount >= rule.MinimumMarketplaces) < minimumEligibleDays)
            {
                continue;
            }

            var newestClose = window.Where(day => day.ClosePrice is not null).MaxBy(day => day.PriceDate)?.ClosePrice;
            if (newestClose is not { } price || price < rule.MinimumPrice)
            {
                continue;
            }

            var value = Median(window.Where(day => day.ClosePrice is not null).Select(day => day.ClosePrice!.Value * day.TotalQuantity).ToList());
            if (value <= 0m)
            {
                continue;
            }

            eligible.Add((variant, value));
        }

        var selected = eligible
            .GroupBy(candidate => candidate.Variant.ItemIdentifier)
            .Select(group => group.OrderByDescending(candidate => candidate.Value).ThenBy(candidate => candidate.Variant.VariantIdentifier).First())
            .OrderByDescending(candidate => candidate.Value)
            .ThenBy(candidate => candidate.Variant.VariantIdentifier)
            .Take(definition.ConstituentCount > 0 ? definition.ConstituentCount : int.MaxValue)
            .Select(candidate => new IndexCandidate(candidate.Variant.VariantIdentifier, candidate.Value))
            .ToList();

        LogSelected(logger, definition.Slug, asOfDate, isFirstRebalance, variants.Count, eligible.Count, selected.Count);
        return selected;
    }

    private static bool IsSouvenir(string? attributesJson) =>
        GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(attributesJson) is { IsSouvenir: true };

    private static decimal Median(List<decimal> values)
    {
        if (values.Count == 0)
        {
            return 0m;
        }

        values.Sort();
        var middle = values.Count / 2;
        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2m;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index {IndexSlug} selection as of {AsOfDate} (first rebalance {IsFirstRebalance}): {VariantCount} variants examined, {EligibleCount} eligible, {SelectedCount} selected.")]
    private static partial void LogSelected(ILogger logger, string indexSlug, DateOnly asOfDate, bool isFirstRebalance, int variantCount, int eligibleCount, int selectedCount);
}
