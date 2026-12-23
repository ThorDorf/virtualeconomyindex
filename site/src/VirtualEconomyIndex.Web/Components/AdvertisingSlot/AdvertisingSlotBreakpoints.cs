namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <param name="Desktop">Shown from 768 pixels.</param>
/// <param name="Mobile">Shown below 768 pixels.</param>
public sealed record AdvertisingSlotBreakpoints(bool Desktop, bool Mobile)
{
    public static AdvertisingSlotBreakpoints Both { get; } = new(true, true);
}
