using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// A slot is rendered only when <c>Advertising:Enabled</c> and <c>Advertising:Slots:{SlotName}:Enabled</c> are true and
/// the page has not set <c>ViewData["HideAdvertising"]</c> to true. An <see cref="AdvertisingSlotOverride"/> replaces
/// all of this. The server never reads the <c>advertising-free</c> cookie (decision MON-7).
/// </summary>
public sealed class DefaultAdvertisingSlotPolicy : IAdvertisingSlotPolicy
{
    private readonly IOptionsMonitor<AdvertisingSlotOptions> options;

    public DefaultAdvertisingSlotPolicy(IOptionsMonitor<AdvertisingSlotOptions> options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public bool IsRendered(AdvertisingSlotName slot, ViewContext viewContext)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        var slotOverride = AdvertisingSlotOverride.From(viewContext.HttpContext);
        if (slotOverride is not null)
        {
            return slotOverride.Rendered;
        }

        var current = options.CurrentValue;
        return current.Enabled
            && current.IsSlotEnabled(slot)
            && viewContext.ViewData[LayoutViewDataKeys.HideAdvertising] is not true;
    }
}
