using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>The 30-day change of the median price is beyond the flat range: direction and percent.</summary>
public sealed class GroupTrendFamily(IOptions<GroupSummaryOptions> options) : GroupSentenceFamilyBase
{
    public override string Key => "GroupTrend";

    public override int Order => 30;

    public override bool Applies(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.GroupName)
            && facts.ThirtyDayMedianChangePercent is { } change
            && Math.Abs(change) > options.Value.FlatTrendPercent;
    }

    public override IReadOnlyDictionary<string, string> GetValues(GroupSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["group"] = facts.GroupName;
        if (facts.ThirtyDayMedianChangePercent is { } change)
        {
            values["direction"] = Direction(change);
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        return values;
    }
}
