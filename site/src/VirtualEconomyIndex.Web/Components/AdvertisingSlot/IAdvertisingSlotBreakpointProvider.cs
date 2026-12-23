using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>Whether a rendered slot is shown at both widths or at one of them only.</summary>
public interface IAdvertisingSlotBreakpointProvider
{
    AdvertisingSlotBreakpoints GetBreakpoints(AdvertisingSlotName slot, ViewContext viewContext);
}
