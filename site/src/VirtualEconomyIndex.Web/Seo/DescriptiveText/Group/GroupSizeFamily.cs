using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>The number of priced items in the group and their median price.</summary>
public sealed class GroupSizeFamily : GroupSentenceFamilyBase
{
    public override string Key => "GroupSize";

    public override int Order => 10;

    public override bool Applies(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.GroupName)
            && facts.PricedItemCount >= 2
            && facts.MedianPrice is >= 0;
    }

    public override IReadOnlyDictionary<string, string> GetValues(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["group"] = facts.GroupName;
        values["count"] = SummaryNumberFormats.Count(facts.PricedItemCount);
        if (facts.MedianPrice is { } median)
        {
            values["median"] = SummaryNumberFormats.Money(median);
        }

        return values;
    }
}
