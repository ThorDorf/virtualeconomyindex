using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

/// <summary>
/// The shared shape of the group families: the four phrasing keys, and the resource file named after the concrete
/// family class (<c>Resources/Seo/DescriptiveText/Group/&lt;FamilyClass&gt;.resx</c>).
/// </summary>
public abstract class GroupSentenceFamilyBase : ISentenceFamily<GroupSummaryFacts>
{
    private static readonly IReadOnlyList<string> PhrasingKeys = ["Phrasing1", "Phrasing2", "Phrasing3", "Phrasing4"];

    public abstract string Key { get; }

    public abstract int Order { get; }

    public Type ResourceType => GetType();

    public IReadOnlyList<string> PhrasingResourceKeys => PhrasingKeys;

    public abstract bool Applies(GroupSummaryFacts facts);

    public abstract IReadOnlyDictionary<string, string> GetValues(GroupSummaryFacts facts);

    protected static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);

    protected static string Direction(decimal change) => change > 0 ? "risen" : "fallen";
}
