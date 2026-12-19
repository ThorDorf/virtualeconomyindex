using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>The 30-day price change of the case, of any size that rounds to at least 0.1 percent: direction, percent and price.</summary>
public sealed class CaseTrendFamily : CaseSentenceFamilyBase
{
    public override string Key => "CaseTrend";

    public override int Order => 50;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && facts.CasePrice is not null
            && facts.ThirtyDayChangePercent is { } change
            && Math.Round(Math.Abs(change), 1) > 0;
    }

    public override IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["case"] = facts.CaseName;
        if (facts.CasePrice is { } price)
        {
            values["price"] = SummaryNumberFormats.Money(price);
        }

        if (facts.ThirtyDayChangePercent is { } change)
        {
            values["direction"] = Direction(change);
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        return values;
    }
}
