namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>One item of an <see cref="ItemsMovedPayload"/>.</summary>
/// <param name="Name">The full name with its version.</param>
/// <param name="Path">The path of its page.</param>
/// <param name="PriceText">The typical price now.</param>
/// <param name="IsRise">True when it rose.</param>
/// <param name="ChangeText">The size of the move without its sign, such as "12.4%".</param>
/// <param name="PictureAddress">A real picture, absolute or on this site, or null.</param>
public sealed record ItemsMovedItem(string Name, string Path, string PriceText, bool IsRise, string ChangeText, string? PictureAddress);
