using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>The 30-day change of the median price is within the flat range: percent.</summary>
public sealed class GroupFlatTrendFamily(IOptions<GroupSummaryOptions> options) : GroupSentenceFamilyBase
{
    public override string Key => "GroupFlatTrend";

    public override int Order => 40;

    public override bool Applies(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.GroupName)
            && facts.ThirtyDayMedianChangePercent is { } change
            && Math.Abs(change) <= options.Value.FlatTrendPercent;
    }

    public override IReadOnlyDictionary<string, string> GetValues(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["group"] = facts.GroupName;
        if (facts.ThirtyDayMedianChangePercent is { } change)
        {
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        return values;
    }
}
