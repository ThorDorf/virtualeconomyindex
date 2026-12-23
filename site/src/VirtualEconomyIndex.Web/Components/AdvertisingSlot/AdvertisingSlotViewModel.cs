namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>What one rendered slot container shows (design document section 3.5).</summary>
/// <param name="KebabName">The slot name in lowercase with hyphens, for example <c>in-content</c>.</param>
/// <param name="WidthClass">A class, with a space before it, for a slot shown at one width only; otherwise empty.</param>
/// <param name="LabelText">"From Virtual Economy Index" for the house promotion, "Advertisement" for a network.</param>
/// <param name="PromotionHidden">True when a network is named: the network script reveals the promotion if nothing fills the slot.</param>
/// <param name="Promotion">What the slot shows while no advertisement fills it.</param>
/// <param name="CloseButtonLabel">The accessible name of the close button; null when the slot has none.</param>
public sealed record AdvertisingSlotViewModel(
    string KebabName,
    string WidthClass,
    string LabelText,
    bool PromotionHidden,
    HousePromotion Promotion,
    string? CloseButtonLabel);
