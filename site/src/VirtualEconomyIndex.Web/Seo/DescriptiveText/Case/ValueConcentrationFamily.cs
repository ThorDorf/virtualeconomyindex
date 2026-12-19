using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>Most of the expected value comes from a few items: their count and share, and the top item and its share.</summary>
public sealed class ValueConcentrationFamily : CaseSentenceFamilyBase
{
    public override string Key => "CaseValueConcentration";

    public override int Order => 40;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && HasText(facts.TopItemName)
            && facts.TopItemCount is >= 2
            && facts.TopItemsValueSharePercent is > 0 and <= 100
            && facts.TopItemValueSharePercent is > 0 and <= 100;
    }

    public override IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["case"] = facts.CaseName;
        if (HasText(facts.TopItemName))
        {
            values["topItem"] = facts.TopItemName!;
        }

        if (facts.TopItemCount is { } count)
        {
            values["count"] = SummaryNumberFormats.Count(count);
        }

        if (facts.TopItemsValueSharePercent is { } topPercent)
        {
            values["topPercent"] = SummaryNumberFormats.Percent(topPercent);
        }

        if (facts.TopItemValueSharePercent is { } itemPercent)
        {
            values["itemPercent"] = SummaryNumberFormats.Percent(itemPercent);
        }

        return values;
    }
}
