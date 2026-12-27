namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>One place of a loadout, such as the knife.</summary>
public sealed class LoadoutSlotOptions
{
    /// <summary>The <c>slot</c> of the skins in <c>loadout-skins.json</c>.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>How much a more expensive skin improves this place.</summary>
    public double PriceWeight { get; set; }

    /// <summary>What it costs the choice to leave the place empty; null when it must be filled.</summary>
    public double? LeavingOutWeight { get; set; }
}
