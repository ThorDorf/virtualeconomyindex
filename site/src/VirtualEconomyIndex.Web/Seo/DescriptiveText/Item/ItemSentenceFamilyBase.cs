using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

/// <summary>
/// The shared shape of the item families: the four phrasing keys, and the resource file named after the concrete
/// family class (<c>Resources/Seo/DescriptiveText/Item/&lt;FamilyClass&gt;.resx</c>).
/// </summary>
public abstract class ItemSentenceFamilyBase : ISentenceFamily<ItemSummaryFacts>
{
    private static readonly IReadOnlyList<string> PhrasingKeys = ["Phrasing1", "Phrasing2", "Phrasing3", "Phrasing4"];

    public abstract string Key { get; }

    public abstract int Order { get; }

    public Type ResourceType => GetType();

    public IReadOnlyList<string> PhrasingResourceKeys => PhrasingKeys;

    public abstract bool Applies(ItemSummaryFacts facts);

    public abstract IReadOnlyDictionary<string, string> GetValues(ItemSummaryFacts facts);

    protected static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);
}
