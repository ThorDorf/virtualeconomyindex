namespace VirtualEconomyIndex.Web.Components.AdvertisingSlot;

/// <summary>What one rendered slot container shows (design document section 3.5).</summary>
/// <param name="KebabName">The slot name in lowercase with hyphens, for example <c>in-content</c>.</param>
/// <param name="LabelText">"From Virtual Economy Index" for the house promotion, "Advertisement" for a network.</param>
/// <param name="PromotionHidden">True when a network is named: the network script reveals the promotion if nothing fills the slot.</param>
/// <param name="PromotionHeading">The house promotion's one line of heading-4 text.</param>
/// <param name="PromotionText">The house promotion's one line of muted text.</param>
/// <param name="PromotionActionText">The text of the house promotion's tertiary button.</param>
/// <param name="PromotionActionUrl">The site-relative URL the tertiary button links to.</param>
/// <param name="CloseButtonLabel">The accessible name of the close button; null when the slot has none.</param>
public sealed record AdvertisingSlotViewModel(
    string KebabName,
    string LabelText,
    bool PromotionHidden,
    string PromotionHeading,
    string PromotionText,
    string PromotionActionText,
    string PromotionActionUrl,
    string? CloseButtonLabel);
