namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

/// <summary>One slot on one type of page: <c>Advertising:PageTypes:{PageType}:{SlotName}</c>. A slot that is not listed is not shown.</summary>
public sealed class AdvertisingPlacementOptions
{
    /// <summary>Shown from 768 pixels.</summary>
    public bool Desktop { get; set; }

    /// <summary>Shown below 768 pixels.</summary>
    public bool Mobile { get; set; }

    /// <summary>How often a page may repeat the slot; only <c>InContent</c> is ever repeated.</summary>
    public int MaximumPerPage { get; set; } = 1;
}
