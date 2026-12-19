using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>Two or more marketplaces list the case at different prices: cheapest marketplace, lowest and highest price and the gap.</summary>
public sealed class CaseCheapestMarketplaceFamily : CaseSentenceFamilyBase
{
    private const int MinimumMarketplaceCount = 2;

    public override string Key => "CaseCheapestMarketplace";

    public override int Order => 60;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && facts.MarketplaceCount >= MinimumMarketplaceCount
            && HasText(facts.CheapestMarketplaceName)
            && facts.LowestPrice is { } low
            && facts.HighestPrice is { } high
            && low >= 0
            && high > low;
    }

    public override IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["case"] = facts.CaseName;
        values["count"] = SummaryNumberFormats.Count(facts.MarketplaceCount);
        if (HasText(facts.CheapestMarketplaceName))
        {
            values["marketplace"] = facts.CheapestMarketplaceName!;
        }

        if (facts.LowestPrice is { } low)
        {
            values["low"] = SummaryNumberFormats.Money(low);
        }

        if (facts.HighestPrice is { } high)
        {
            values["high"] = SummaryNumberFormats.Money(high);
            if (facts.LowestPrice is { } lowest && high > 0)
            {
                values["percent"] = SummaryNumberFormats.Percent((high - lowest) / high * 100m);
            }
        }

        return values;
    }
}
