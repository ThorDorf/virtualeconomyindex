using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.ItemDeck;

/// <summary>Shows an <see cref="ItemDeckContent"/>. It swipes without a script; the script adds two buttons and lets the prices count.</summary>
public sealed class ItemDeckViewComponent : ViewComponent
{
    private const int MediumPriceLength = 10;
    private const int LongPriceLength = 14;
    private const int LongNameLength = 22;

    /// <summary>A longer name is set in smaller type on a phone.</summary>
    public static string? NameClassOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Length > LongNameLength ? " item-deck__name--long" : null;
    }

    /// <summary>A longer price is set in smaller type, so that it stays in one row on a phone.</summary>
    public static string? PriceClassOf(string priceText)
    {
        ArgumentNullException.ThrowIfNull(priceText);
        return priceText.Length > LongPriceLength ? " item-deck__price--long" : priceText.Length > MediumPriceLength ? " item-deck__price--medium" : null;
    }

    public IViewComponentResult Invoke(ItemDeckContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ItemDeck/Default.cshtml", content);
    }
}
