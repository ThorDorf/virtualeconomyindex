using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The texts of the price lists: the one written for the game (<c>runes.Heading.rs3</c>), or else the common one (<c>runes.LinkText</c>).</summary>
public static class ItemPriceListTexts
{
    private const int DaysPerYear = 365;

    public static LocalizedString OfGame(this IStringLocalizer<ItemPriceListModel> text, string gameSlug, string key, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[$"{key}.{gameSlug}", arguments];
        return ofGame.ResourceNotFound ? text[key, arguments] : ofGame;
    }

    /// <summary>The text of a price change over a year, or that over <paramref name="days"/> days (<c>ColumnYear</c> and <c>ColumnYearDays</c>), where {0} is the number of days.</summary>
    public static LocalizedString OfWindow(this IStringLocalizer<ItemPriceListModel> text, string key, int days, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);
        return days >= DaysPerYear ? text[key, arguments] : text[key + "Days", [days, .. arguments]];
    }
}
