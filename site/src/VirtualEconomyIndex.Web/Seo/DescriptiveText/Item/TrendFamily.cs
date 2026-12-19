using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>The 30-day change is beyond the flat range: item, direction, percent, price then and price now.</summary>
public sealed class TrendFamily(IOptions<ItemSummaryOptions> options) : ItemSentenceFamilyBase
{
    public override string Key => "ItemTrend";

    public override int Order => 10;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && facts.CurrentPrice is not null
            && facts.PriceThirtyDaysAgo is not null
            && facts.ThirtyDayChangePercent is { } change
            && Math.Abs(change) > options.Value.FlatTrendPercent;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["item"] = facts.ItemName };
        if (facts.ThirtyDayChangePercent is { } change)
        {
            values["direction"] = change > 0 ? "risen" : "fallen";
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        if (facts.PriceThirtyDaysAgo is { } from)
        {
            values["from"] = SummaryNumberFormats.Money(from);
        }

        if (facts.CurrentPrice is { } to)
        {
            values["to"] = SummaryNumberFormats.Money(to);
        }

        return values;
    }
}
