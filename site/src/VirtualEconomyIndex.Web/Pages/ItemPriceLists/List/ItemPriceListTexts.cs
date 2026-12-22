using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The texts of a list: those written for the game (<c>rs3.runes.Heading</c>), or else those of every game with such a list (<c>runes.LinkText</c>).</summary>
public static class ItemPriceListTexts
{
    public static LocalizedString OfList(this IStringLocalizer<ItemPriceListModel> text, string gameSlug, string listSlug, string name, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[$"{gameSlug}.{listSlug}.{name}", arguments];
        return ofGame.ResourceNotFound ? text[$"{listSlug}.{name}", arguments] : ofGame;
    }
}
