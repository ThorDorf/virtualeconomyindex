using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// The keys of the <c>Advertising</c> section that the slot container reads (architecture document section 8, decisions
/// MON-4 and MON-7). The defaults render no slot at all.
/// </summary>
public sealed class AdvertisingSlotOptions
{
    public const string SectionName = "Advertising";

    /// <summary>The value of <see cref="Network"/> under which an enabled slot shows the house promotion.</summary>
    public const string NoNetwork = "None";

    /// <summary><c>Advertising:Enabled</c>; default false. When false no slot is rendered.</summary>
    public bool Enabled { get; set; }

    /// <summary><c>Advertising:Network</c>; default <see cref="NoNetwork"/>.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Network { get; set; } = NoNetwork;

    /// <summary><c>Advertising:Slots:{SlotName}</c>, keyed by the slot name; a missing entry is a disabled slot.</summary>
    public Dictionary<string, AdvertisingSlotSettings> Slots { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>True when <c>Advertising:Slots:{slot}:Enabled</c> is true.</summary>
    public bool IsSlotEnabled(AdvertisingSlotName slot) =>
        Slots.TryGetValue(slot.ToString(), out var settings) && settings.Enabled;

    /// <summary>True when <paramref name="network"/> is <see cref="NoNetwork"/>, compared without regard to case.</summary>
    public static bool IsNoNetwork(string network) =>
        string.Equals(network, NoNetwork, StringComparison.OrdinalIgnoreCase);
}
