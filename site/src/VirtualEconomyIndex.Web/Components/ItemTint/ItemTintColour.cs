namespace VirtualEconomyIndex.Web.Components.ItemTint;

/// <summary>
/// The background colour of an item: one of twelve hues, 30 degrees apart, or no hue. It is worked out once per item from its
/// picture and stored; the stylesheet turns it into a readable light and dark colour (<c>tokens/item-tint.css</c>).
/// </summary>
public static class ItemTintColour
{
    /// <summary>The number of hues.</summary>
    public const int HueCount = 12;

    /// <summary>The hue of an item without a picture: always the same for the same name, 0 to 11.</summary>
    public static int OfName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Aggregate(0, (sum, character) => ((sum * 31) + character) % 9973) % HueCount;
    }

    /// <summary>The value of the <c>data-item-tint</c> attribute; an item without a stored hue is neutral.</summary>
    /// <param name="hue">0 to 11, or null.</param>
    public static string AttributeValue(int? hue)
    {
        if (hue is < 0 or >= HueCount)
        {
            throw new ArgumentOutOfRangeException(nameof(hue), hue, $"A hue is 0 to {HueCount - 1}.");
        }

        return hue?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none";
    }
}
