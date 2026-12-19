using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>The case left the drop pool: case, date and the price change since then (the second half of playbook family 2).</summary>
public sealed class RetiredSupplyFamily : CaseSentenceFamilyBase
{
    public override string Key => "CaseRetiredSupply";

    public override int Order => 30;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && !facts.IsInActiveDropPool
            && facts.LeftDropPoolOn is not null
            && facts.ChangeSinceDropPoolExitPercent is { } change
            && Math.Round(Math.Abs(change), 1) > 0;
    }

    public override IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["case"] = facts.CaseName;
        if (facts.LeftDropPoolOn is { } date)
        {
            values["date"] = date.ToString("MMMM d, yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        }

        if (facts.ChangeSinceDropPoolExitPercent is { } change)
        {
            values["direction"] = Direction(change);
            values["percent"] = SummaryNumberFormats.Percent(change);
        }

        return values;
    }
}
