using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>Trading volume is known: units sold in seven days and the top-percent position by volume.</summary>
public sealed class LiquidityFamily : ItemSentenceFamilyBase
{
    public override string Key => "ItemLiquidity";

    public override int Order => 50;

    public override bool Applies(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.ItemName)
            && facts.UnitsSoldSevenDays is >= 0
            && facts.VolumeTopPercent is > 0 and <= 100;
    }

    public override IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal) { ["item"] = facts.ItemName };
        if (facts.UnitsSoldSevenDays is { } units)
        {
            values["units"] = SummaryNumberFormats.Count(units);
        }

        if (facts.VolumeTopPercent is { } top)
        {
            values["top"] = SummaryNumberFormats.Percent(top);
        }

        return values;
    }
}
