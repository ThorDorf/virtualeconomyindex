namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// The advertising slots of design document section 3.5 (research names A1 to A5). The names are also the configuration
/// keys under <c>Advertising:Slots</c> (architecture document section 8).
/// </summary>
public enum AdvertisingSlotName
{
    /// <summary>A1: between the header and the page.</summary>
    Leaderboard,

    /// <summary>A2: top of the right rail, at 1280 pixels and above only.</summary>
    Rail,

    /// <summary>A3: between two page sections.</summary>
    InContent,

    /// <summary>A5: after the last page section.</summary>
    AfterContent,

    /// <summary>A4: fixed to the bottom of the viewport, below 768 pixels only.</summary>
    Anchor,
}
