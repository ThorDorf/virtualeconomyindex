using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Advertising.Options;

namespace VirtualEconomyIndex.Web.Features.Advertising.SlotPolicy;

/// <summary>
/// A slot is shown only when the default policy allows it and the type of the page has it. The answer depends on configuration, the
/// type of the page and its path, never on the visitor, because every visitor gets the same HTML (decision HOST-2). Scoped: it
/// counts the slots of one request.
/// </summary>
public sealed class PageTypeAdvertisingSlotPolicy(IOptionsMonitor<AdvertisingSlotOptions> slotOptions, IOptionsMonitor<AdvertisingOptions> options)
    : IAdvertisingSlotPolicy, IAdvertisingSlotBreakpointProvider
{
    private readonly DefaultAdvertisingSlotPolicy defaultPolicy = new(slotOptions);
    private readonly Dictionary<AdvertisingSlotName, int> rendered = [];

    public bool IsRendered(AdvertisingSlotName slot, ViewContext viewContext)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        if (!defaultPolicy.IsRendered(slot, viewContext))
        {
            return false;
        }

        if (AdvertisingSlotOverride.From(viewContext.HttpContext) is not null)
        {
            return true;
        }

        if (viewContext.HttpContext.Response.StatusCode >= StatusCodes.Status400BadRequest
            || ForbiddenAdvertisingPaths.Contains(viewContext.HttpContext.Request.Path)
            || Find(slot, viewContext) is not { } placement
            || (!placement.Desktop && !placement.Mobile))
        {
            return false;
        }

        var count = rendered.GetValueOrDefault(slot);
        rendered[slot] = count + 1;
        return count < placement.MaximumPerPage;
    }

    public AdvertisingSlotBreakpoints GetBreakpoints(AdvertisingSlotName slot, ViewContext viewContext)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        return AdvertisingSlotOverride.From(viewContext.HttpContext) is null && Find(slot, viewContext) is { } placement
            ? new AdvertisingSlotBreakpoints(placement.Desktop, placement.Mobile)
            : AdvertisingSlotBreakpoints.Both;
    }

    private AdvertisingPlacementOptions? Find(AdvertisingSlotName slot, ViewContext viewContext) =>
        viewContext.ViewData[LayoutViewDataKeys.PageType] is string pageType
        && options.CurrentValue.PageTypes.TryGetValue(pageType, out var slots)
            ? slots.GetValueOrDefault(slot)
            : null;
}
