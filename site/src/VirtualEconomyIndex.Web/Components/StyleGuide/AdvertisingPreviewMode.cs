using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// The three ways the layout page shows advertising, chosen by its <c>advertising</c> query parameter: not rendered, the
/// house promotion (network <c>None</c>) and an empty network box (network <c>Example</c>). Each carries the override
/// the style guide stores in <c>HttpContext.Items</c>.
/// </summary>
public sealed record AdvertisingPreviewMode(string Name, AdvertisingSlotOverride SlotOverride)
{
    /// <summary>The query parameter that selects the mode.</summary>
    public const string QueryParameterName = "advertising";

    public static readonly AdvertisingPreviewMode None = new("none", new AdvertisingSlotOverride(false, AdvertisingSlotOptions.NoNetwork));
    public static readonly AdvertisingPreviewMode House = new("house", new AdvertisingSlotOverride(true, AdvertisingSlotOptions.NoNetwork));
    public static readonly AdvertisingPreviewMode Network = new("network", new AdvertisingSlotOverride(true, "Example"));

    /// <summary>The three modes in the order none, house, network.</summary>
    public static IReadOnlyList<AdvertisingPreviewMode> All { get; } = [None, House, Network];

    /// <summary>The mode named <paramref name="name"/>; <see cref="None"/> when it is empty; <c>null</c> when it is not a mode.</summary>
    public static AdvertisingPreviewMode? Find(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return None;
        }

        return All.FirstOrDefault(mode => string.Equals(mode.Name, name, StringComparison.Ordinal));
    }
}
