namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// Replaces configuration for one request when stored in <c>HttpContext.Items[<see cref="ItemKey"/>]</c>. Only the
/// style guide sets it, to show every slot in every mode. It also wins over <c>ViewData["HideAdvertising"]</c>, which
/// the style guide sets on all of its pages.
/// </summary>
/// <param name="Rendered">Whether every slot is rendered.</param>
/// <param name="Network">The network name used instead of <c>Advertising:Network</c>.</param>
public sealed record AdvertisingSlotOverride(bool Rendered, string Network)
{
    public const string ItemKey = "VirtualEconomyIndex.AdvertisingSlotOverride";

    /// <summary>The override stored for the request, or null.</summary>
    public static AdvertisingSlotOverride? From(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return httpContext.Items.TryGetValue(ItemKey, out var value) ? value as AdvertisingSlotOverride : null;
    }
}
