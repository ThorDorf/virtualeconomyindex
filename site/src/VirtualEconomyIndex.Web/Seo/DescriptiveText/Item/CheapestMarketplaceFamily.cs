using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>Two or more marketplaces list the item at different prices: cheapest and dearest marketplace and the gap.</summary>
public sealed class CheapestMarketplaceFamily : ItemSentenceFamilyBase
{
    private const int MinimumMarketplaceCount = 2;

    public override string Key => "ItemCheapestMarketplace";

    public override int Order => 30;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && facts.MarketplaceCount >= MinimumMarketplaceCount
            && HasText(facts.CheapestMarketplaceName)
            && HasText(facts.DearestMarketplaceName)
            && facts.LowestPrice is { } low
            && facts.HighestPrice is { } high
            && low >= 0
            && high > low;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["item"] = facts.ItemName,
            ["count"] = SummaryNumberFormats.Count(facts.MarketplaceCount),
        };
        if (HasText(facts.CheapestMarketplaceName))
        {
            values["marketplace"] = facts.CheapestMarketplaceName!;
        }

        if (HasText(facts.DearestMarketplaceName))
        {
            values["otherMarketplace"] = facts.DearestMarketplaceName!;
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
