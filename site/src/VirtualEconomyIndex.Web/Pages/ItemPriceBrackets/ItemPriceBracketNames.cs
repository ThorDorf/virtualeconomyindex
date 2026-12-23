using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>The words of a list: "AK-47 skins under $10" or "Cheapest knives".</summary>
public sealed class ItemPriceBracketNames(IStringLocalizer<ItemPriceBracketModel> text, IStringLocalizer<ItemListText> listText)
{
    /// <summary>The name of the list, for its heading and for links to it.</summary>
    public string HeadingOf(ItemPriceBracketContent list) => Write(list, "Heading");

    /// <summary>The name among the other lists of the same weapon: "Under $10" or "Cheapest".</summary>
    public string ChoiceOf(ItemPriceBracketDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.MaximumPrice is { } price ? text["Under.Choice", PriceText(price)].Value : text["Cheapest.Choice"].Value;
    }

    /// <summary>A text of the page. {0} is the plural in a sentence, {1} the same in a title and {2} the budget; <paramref name="arguments"/> follow.</summary>
    public string Write(ItemPriceBracketContent list, string part, params ReadOnlySpan<object> arguments)
    {
        ArgumentNullException.ThrowIfNull(list);
        var names = ItemListNames.For(listText, list.Category.Path, list.Category.Name);
        var phrase = text["Phrase." + list.Category.Path] is { ResourceNotFound: false } own ? own.Value : names.ListPhrase;
        var title = text["Title." + list.Category.Path] is { ResourceNotFound: false } ownTitle ? ownTitle.Value : names.ListName;
        var key = (list.Definition.MaximumPrice is null ? "Cheapest." : "Under.") + part;
        var written = text[key, [phrase, title, PriceText(list.Definition.MaximumPrice ?? 0), .. arguments]].Value;
        return char.ToUpperInvariant(written[0]) + written[1..];
    }

    private static string PriceText(int price) => "$" + price.ToString("N0", CultureInfo.InvariantCulture);
}
