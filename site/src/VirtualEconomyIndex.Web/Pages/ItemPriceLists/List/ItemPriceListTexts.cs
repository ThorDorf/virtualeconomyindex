using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The texts that name the days of the long price change.</summary>
public static class ItemPriceListTexts
{
    private const int DaysPerYear = 365;

    /// <summary>The text of a price change over a year, or that over <paramref name="days"/> days (<c>ColumnYear</c> and <c>ColumnYearDays</c>), where {0} is the number of days.</summary>
    public static string OfWindow(this IStringLocalizer<ItemPriceListModel> text, string key, string gameSlug, int days, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);
        return days >= DaysPerYear ? text.ForGame(key, gameSlug, arguments) : text.ForGame(key + "Days", gameSlug, [days, .. arguments]);
    }
}
