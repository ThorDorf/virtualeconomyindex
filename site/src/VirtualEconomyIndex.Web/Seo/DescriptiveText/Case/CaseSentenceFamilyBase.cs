using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;

/// <summary>
/// The shared shape of the case families: the four phrasing keys, and the resource file named after the concrete
/// family class (<c>Resources/Seo/DescriptiveText/Case/&lt;FamilyClass&gt;.resx</c>).
/// </summary>
public abstract class CaseSentenceFamilyBase : ISentenceFamily<CaseSummaryFacts>
{
    private static readonly IReadOnlyList<string> PhrasingKeys = ["Phrasing1", "Phrasing2", "Phrasing3", "Phrasing4"];

    public abstract string Key { get; }

    public abstract int Order { get; }

    public Type ResourceType => GetType();

    public IReadOnlyList<string> PhrasingResourceKeys => PhrasingKeys;

    public abstract bool Applies(CaseSummaryFacts facts);

    public abstract IReadOnlyDictionary<string, string> GetValues(CaseSummaryFacts facts);

    protected static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    protected static string Direction(decimal change) => change > 0 ? "risen" : "fallen";
}
