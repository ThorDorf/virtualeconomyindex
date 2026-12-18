using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// Decides whether a slot is rendered on the page being rendered (decision MON-7). Registered with <c>TryAddScoped</c>,
/// so workstream MON can register its own implementation for per-page-type rules first.
/// </summary>
public interface IAdvertisingSlotPolicy
{
    bool IsRendered(AdvertisingSlotName slot, ViewContext viewContext);
}
