namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The alert that a sign-in link saves, as its email shows it.</summary>
/// <param name="ItemName">The full name with its version.</param>
/// <param name="Condition">What the alert waits for, such as "Falls to $25.00".</param>
/// <param name="PictureAddress">A real picture of the item, or null.</param>
public sealed record MagicLinkAlert(string ItemName, string Condition, string? PictureAddress);
