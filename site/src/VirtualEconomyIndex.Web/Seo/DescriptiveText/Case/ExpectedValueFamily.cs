using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>The average value of the contents against the case price: case, expected value, price and return.</summary>
public sealed class ExpectedValueFamily : CaseSentenceFamilyBase
{
    public override string Key => "CaseExpectedValue";

    public override int Order => 10;

    public override bool Applies(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return HasText(facts.CaseName)
            && facts.CasePrice is > 0
            && facts.ExpectedValue is >= 0
            && facts.ReturnPercent is >= 0;
    }

    public override IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        values["case"] = facts.CaseName;
        if (facts.ExpectedValue is { } expectedValue)
        {
            values["expectedValue"] = SummaryNumberFormats.Money(expectedValue);
        }

        if (facts.CasePrice is { } price)
        {
            values["price"] = SummaryNumberFormats.Money(price);
        }

        if (facts.ReturnPercent is { } percent)
        {
            values["percent"] = SummaryNumberFormats.Percent(percent);
        }

        return values;
    }
}
