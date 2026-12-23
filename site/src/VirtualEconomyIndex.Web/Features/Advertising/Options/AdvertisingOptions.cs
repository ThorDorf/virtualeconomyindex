using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

/// <summary>
/// The <c>Advertising</c> configuration section, with its values in <c>Configuration/Web.Advertising.json</c>. Everything is
/// switched off as shipped (decisions MON-4 and MON-7). The slot component binds the keys it needs from the same section.
/// </summary>
public sealed class AdvertisingOptions
{
    public const string SectionName = "Advertising";

    public bool Enabled { get; set; }

    public AdvertisingNetworkName Network { get; set; } = AdvertisingNetworkName.None;

    /// <summary>Whether pages load the script of an advertising network.</summary>
    public bool ShowsNetwork => Enabled && Network != AdvertisingNetworkName.None;

    /// <summary>Whether a visitor who declined cookies still gets advertisements without personal data. Needs a legal check first.</summary>
    public bool ServeWithoutConsent { get; set; }

    /// <summary>Sites that never pay us (decision POS-5): no advertisement, no affiliate link and no featured place. Named, not a list, so that adding one never replaces another.</summary>
    public Dictionary<string, bool> BlockedAdvertiserDomains { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The slots of each type of page; the keys are the values of <c>ViewData["PageType"]</c>.</summary>
    public Dictionary<string, Dictionary<AdvertisingSlotName, AdvertisingPlacementOptions>> PageTypes { get; } = new(StringComparer.Ordinal);

    public Dictionary<AdvertisingNetworkName, AdvertisingNetworkOptions> Networks { get; } = [];
}
