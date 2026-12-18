using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>The 30-day change is within the flat range: item, weapon, percent and current price.</summary>
public sealed class FlatTrendFamily(IOptions<ItemSummaryOptions> options) : ItemSentenceFamilyBase
{
    public override string Key => "ItemFlatTrend";

    public override int Order => 20;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && HasText(facts.WeaponName)
            && facts.CurrentPrice is not null
            && facts.ThirtyDayChangePercent is { } change
            && Math.Abs(change) <= options.Value.FlatTrendPercent;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["item"] = facts.ItemName,
            ["weapon"] = facts.WeaponName,
        };
        if (facts.ThirtyDayChangePercent is { } change)
        {
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        if (facts.CurrentPrice is { } to)
        {
            values["to"] = SummaryNumberFormats.Money(to);
        }

        return values;
    }
}
