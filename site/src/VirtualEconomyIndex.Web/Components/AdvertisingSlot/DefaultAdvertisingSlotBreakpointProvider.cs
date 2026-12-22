using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>Every rendered slot is shown at both widths.</summary>
public sealed class DefaultAdvertisingSlotBreakpointProvider : IAdvertisingSlotBreakpointProvider
{
    public AdvertisingSlotBreakpoints GetBreakpoints(AdvertisingSlotName slot, ViewContext viewContext) => AdvertisingSlotBreakpoints.Both;
}
