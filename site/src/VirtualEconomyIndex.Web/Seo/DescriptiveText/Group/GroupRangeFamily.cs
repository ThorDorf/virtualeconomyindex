using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>The cheapest and the dearest item of the group with their prices.</summary>
public sealed class GroupRangeFamily : GroupSentenceFamilyBase
{
    public override string Key => "GroupRange";

    public override int Order => 20;

    public override bool Applies(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.GroupName)
            && HasText(facts.CheapestItemName)
            && HasText(facts.DearestItemName)
            && facts.CheapestItemPrice is { } cheapest
            && facts.DearestItemPrice is { } dearest
            && cheapest >= 0
            && dearest >= cheapest;
    }

    public override IReadOnlyDictionary<string, string> GetValues(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["group"] = facts.GroupName;
        if (HasText(facts.CheapestItemName))
        {
            values["cheapest"] = facts.CheapestItemName!;
        }

        if (HasText(facts.DearestItemName))
        {
            values["dearest"] = facts.DearestItemName!;
        }

        if (facts.CheapestItemPrice is { } cheapestPrice)
        {
            values["cheapestPrice"] = SummaryNumberFormats.Money(cheapestPrice);
        }

        if (facts.DearestItemPrice is { } dearestPrice)
        {
            values["dearestPrice"] = SummaryNumberFormats.Money(dearestPrice);
        }

        return values;
    }
}
