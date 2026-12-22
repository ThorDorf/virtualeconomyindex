using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The texts of the price lists: the one written for the game (<c>runes.Heading.rs3</c>), or else the common one (<c>runes.LinkText</c>).</summary>
public static class ItemPriceListTexts
{
    public static LocalizedString OfGame(this IStringLocalizer<ItemPriceListModel> text, string gameSlug, string key, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[$"{key}.{gameSlug}", arguments];
        return ofGame.ResourceNotFound ? text[key, arguments] : ofGame;
    }
}
