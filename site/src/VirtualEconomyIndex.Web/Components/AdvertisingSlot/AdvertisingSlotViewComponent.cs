using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>
/// One advertising slot container (design document section 3.5, decisions MON-4 and MON-7). A slot that
/// <see cref="IAdvertisingSlotPolicy"/> does not render writes nothing at all. A rendered slot reserves its fixed size
/// and shows the house promotion while <c>Advertising:Network</c> is <c>None</c> (the anchor is then not rendered), or an
/// empty creative box with the promotion hidden when a network is named.
/// </summary>
public sealed class AdvertisingSlotViewComponent : ViewComponent
{
    private readonly IAdvertisingSlotPolicy policy;
    private readonly IAdvertisingSlotBreakpointProvider breakpointProvider;
    private readonly IHousePromotionProvider promotionProvider;
    private readonly IOptionsMonitor<AdvertisingSlotOptions> options;
    private readonly IStringLocalizer<AdvertisingSlotViewComponent> localizer;

    public AdvertisingSlotViewComponent(
        IAdvertisingSlotPolicy policy,
        IAdvertisingSlotBreakpointProvider breakpointProvider,
        IHousePromotionProvider promotionProvider,
        IOptionsMonitor<AdvertisingSlotOptions> options,
        IStringLocalizer<AdvertisingSlotViewComponent> localizer)
    {
        this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
        this.breakpointProvider = breakpointProvider ?? throw new ArgumentNullException(nameof(breakpointProvider));
        this.promotionProvider = promotionProvider ?? throw new ArgumentNullException(nameof(promotionProvider));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    public IViewComponentResult Invoke(AdvertisingSlotName slot)
    {
        if (!policy.IsRendered(slot, ViewContext))
        {
            return Content(string.Empty);
        }

        var network = AdvertisingSlotOverride.From(HttpContext)?.Network ?? options.CurrentValue.Network;
        var housePromotionOnly = AdvertisingSlotOptions.IsNoNetwork(network);
        var isAnchor = slot == AdvertisingSlotName.Anchor;
        if (housePromotionOnly && isAnchor)
        {
            return Content(string.Empty);
        }

        var breakpoints = breakpointProvider.GetBreakpoints(slot, ViewContext);
        var model = new AdvertisingSlotViewModel(
            KebabName: ToKebabName(slot),
            WidthClass: breakpoints switch
            {
                { Desktop: true, Mobile: false } => " advertising-slot--desktop-only",
                { Desktop: false, Mobile: true } => " advertising-slot--mobile-only",
                _ => string.Empty,
            },
            LabelText: localizer[housePromotionOnly ? "LabelHousePromotion" : "LabelAdvertisement"].Value,
            PromotionHidden: !housePromotionOnly,
            Promotion: promotionProvider.GetPromotion(slot, ViewContext),
            CloseButtonLabel: isAnchor ? localizer["CloseAdvertisement"].Value : null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/AdvertisingSlot/Default.cshtml", model);
    }

    /// <summary>The slot name in lowercase with hyphens: <c>InContent</c> becomes <c>in-content</c>.</summary>
    public static string ToKebabName(AdvertisingSlotName slot) => slot switch
    {
        AdvertisingSlotName.Leaderboard => "leaderboard",
        AdvertisingSlotName.Rail => "rail",
        AdvertisingSlotName.InContent => "in-content",
        AdvertisingSlotName.AfterContent => "after-content",
        AdvertisingSlotName.Anchor => "anchor",
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown advertising slot."),
    };
}
