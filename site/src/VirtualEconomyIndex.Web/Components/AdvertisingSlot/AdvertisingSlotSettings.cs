namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>One entry of <c>Advertising:Slots:{SlotName}</c>. Other keys of the entry belong to workstream MON.</summary>
public sealed class AdvertisingSlotSettings
{
    /// <summary><c>Advertising:Slots:{SlotName}:Enabled</c>; default false.</summary>
    public bool Enabled { get; set; }
}
