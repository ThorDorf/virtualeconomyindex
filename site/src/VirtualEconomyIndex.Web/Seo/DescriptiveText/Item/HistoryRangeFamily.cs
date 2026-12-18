using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>Enough stored history exists: the number of days and the lowest and highest price in them.</summary>
public sealed class HistoryRangeFamily(IOptions<ItemSummaryOptions> options) : ItemSentenceFamilyBase
{
    public override string Key => "ItemHistoryRange";

    public override int Order => 60;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && facts.HistoryDays is { } days
            && days >= options.Value.MinimumHistoryDays
            && facts.HistoryLowPrice is { } low
            && facts.HistoryHighPrice is { } high
            && low <= high;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["item"] = facts.ItemName };
        if (facts.HistoryDays is { } days)
        {
            values["days"] = SummaryNumberFormats.Count(days);
        }

        if (facts.HistoryLowPrice is { } low)
        {
            values["low"] = SummaryNumberFormats.Money(low);
        }

        if (facts.HistoryHighPrice is { } high)
        {
            values["high"] = SummaryNumberFormats.Money(high);
        }

        return values;
    }
}
