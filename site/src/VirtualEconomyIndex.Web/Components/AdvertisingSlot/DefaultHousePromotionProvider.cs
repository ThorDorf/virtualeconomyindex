using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>The one promotion of the design document (section 3.5).</summary>
public sealed class DefaultHousePromotionProvider(IStringLocalizer<AdvertisingSlotViewComponent> localizer) : IHousePromotionProvider
{
    /// <summary>The page the action links to (product specification section 5, <c>/account/alerts/</c>).</summary>
    public const string ActionUrl = "/account/alerts/";

    public HousePromotion GetPromotion(AdvertisingSlotName slot, ViewContext viewContext) => new(
        "CreateAlert",
        localizer["PromotionHeading"].Value,
        localizer["PromotionText"].Value,
        localizer["PromotionAction"].Value,
        ActionUrl);
}
