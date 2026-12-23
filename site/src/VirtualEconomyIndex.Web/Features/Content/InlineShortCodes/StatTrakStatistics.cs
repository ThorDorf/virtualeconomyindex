using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>What many StatTrak prices say together.</summary>
public static class StatTrakStatistics
{
    private const decimal PercentPerShare = 100m;

    /// <summary>The middle premium: half of the pairs cost more extra, half less. An average would follow a few extreme items.</summary>
    public static decimal? TypicalPremiumPercent(IEnumerable<StatTrakPriceReadModel> pairs)
    {
        var premiums = pairs.Select(pair => pair.PremiumPercent).Order().ToList();
        return premiums.Count == 0 ? null : (premiums[(premiums.Count - 1) / 2] + premiums[premiums.Count / 2]) / 2m;
    }

    /// <summary>The share of the pairs, in percent, whose StatTrak version is the cheaper one.</summary>
    public static decimal CheaperSharePercent(IEnumerable<StatTrakPriceReadModel> pairs)
    {
        var all = pairs.ToList();
        return all.Count == 0 ? 0m : all.Count(pair => pair.PremiumPercent < 0m) * PercentPerShare / all.Count;
    }
}
