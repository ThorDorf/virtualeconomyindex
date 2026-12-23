using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>Chooses what an enabled slot shows while no advertisement fills it.</summary>
public interface IHousePromotionProvider
{
    HousePromotion GetPromotion(AdvertisingSlotName slot, ViewContext viewContext);
}
