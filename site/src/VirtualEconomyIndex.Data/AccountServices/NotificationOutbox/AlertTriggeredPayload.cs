using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The values of <see cref="NotificationTemplateNames.AlertTriggered"/>. Prices are already written in the currency of the game.</summary>
/// <param name="ItemName">The full name with its version.</param>
/// <param name="ItemPath">The path of its page.</param>
/// <param name="ConditionType">What the alert waits for.</param>
/// <param name="PriceBasis">Which price it watches.</param>
/// <param name="ThresholdText">The price or percentage of the alert.</param>
/// <param name="WindowKey">The window of a percentage alert, or null.</param>
/// <param name="ReferencePriceText">The typical price now, or null when none is current.</param>
/// <param name="ReferencePriceAtUtc">When the typical price was calculated.</param>
/// <param name="ChangeText">The change in the window of the alert, or in 24 hours, or null when unknown.</param>
/// <param name="LowestAskText">The lowest listing, or null when none is current.</param>
/// <param name="LowestAskMarketplaceName">Where the lowest listing is.</param>
/// <param name="LowestAskObservedAtUtc">When the lowest listing was last seen.</param>
/// <param name="AlertCreatedAtUtc">When the visitor set the alert.</param>
/// <param name="IsRepeating">Whether the alert stays on.</param>
/// <param name="PictureAddress">A real picture of the item, absolute or on this site, or null.</param>
public sealed record AlertTriggeredPayload(
    string ItemName,
    string ItemPath,
    AlertConditionType ConditionType,
    AlertPriceBasis PriceBasis,
    string ThresholdText,
    string? WindowKey,
    string? ReferencePriceText,
    DateTime? ReferencePriceAtUtc,
    string? ChangeText,
    string? LowestAskText,
    string? LowestAskMarketplaceName,
    DateTime? LowestAskObservedAtUtc,
    DateTime AlertCreatedAtUtc,
    bool IsRepeating,
    string? PictureAddress = null);
