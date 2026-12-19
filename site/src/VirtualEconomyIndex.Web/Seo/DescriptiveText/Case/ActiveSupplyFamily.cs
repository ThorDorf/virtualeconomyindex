using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>The case is in the active drop pool: case and current price (the first half of playbook family 2).</summary>
public sealed class ActiveSupplyFamily : CaseSentenceFamilyBase
{
    public override string Key => "CaseActiveSupply";

    public override int Order => 20;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && facts.IsInActiveDropPool
            && facts.CasePrice is >= 0;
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

        return values;
    }
}
