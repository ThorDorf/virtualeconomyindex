using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>
/// What the items of a list are called. A weapon list holds "AK-47 skins"; the groups of <c>ItemListText.resx</c> with their own
/// entries (<c>ListPhrase.stickers</c>) are called something else, so no page says "Stickers skins".
/// </summary>
/// <param name="ListName">In a title: <c>AK-47 Skins</c>.</param>
/// <param name="UnitName">What the count in a title counts: <c>Skins</c>.</param>
/// <param name="ListPhrase">Inside a sentence: <c>AK-47 skins</c>.</param>
public sealed record ItemListNames(string ListName, string UnitName, string ListPhrase)
{
    /// <summary>The phrase at the start of a sentence, a heading or a link.</summary>
    public string SentenceStart => char.ToUpperInvariant(ListPhrase[0]) + ListPhrase[1..];

    public static ItemListNames For(IStringLocalizer text, string categoryPath, string categoryName)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrEmpty(categoryPath);
        ArgumentException.ThrowIfNullOrEmpty(categoryName);

        return new ItemListNames(Read("ListName"), Read("UnitName"), Read("ListPhrase"));

        string Read(string key) => text[key + "." + categoryPath] is { ResourceNotFound: false } own ? own.Value : text[key, categoryName].Value;
    }
}
