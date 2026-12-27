namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>One item that moved.</summary>
/// <param name="Kind">The quiet line: the part of the name before its first bar and the variant, such as "AK-47, Field-Tested", or null.</param>
/// <param name="Name">The rest of the name.</param>
/// <param name="Url">The page of the item.</param>
/// <param name="ImageKey">The picture, or null.</param>
/// <param name="HasRisen">Whether the arrow points up.</param>
/// <param name="ChangeText">The change with its sign.</param>
/// <param name="PriceText">The price now.</param>
/// <param name="IsFurther">True for one that a phone leaves out.</param>
public sealed record MoversOverviewTile(string? Kind, string Name, string Url, string? ImageKey, bool HasRisen, string ChangeText, string PriceText, bool IsFurther)
{
    /// <summary>The name in one line, with its first part as it is written elsewhere: "M4A4 The Coalition, Minimal Wear".</summary>
    public string FullName
    {
        get
        {
            var parts = Kind?.Split(", ", 2) ?? [];
            return parts is [var family, var variant] ? $"{family} {Name}, {variant}" : Kind is null ? Name : $"{Name}, {Kind}";
        }
    }
}
