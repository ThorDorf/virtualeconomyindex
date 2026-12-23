namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>The item that an email is about: its picture large on its colour, as on the site.</summary>
/// <param name="Name">The full name.</param>
/// <param name="PictureUrl">The absolute address of a real picture, or null.</param>
/// <param name="Ground">The colour behind it.</param>
/// <param name="Number">The one large number or condition.</param>
/// <param name="Note">One line below it, or null.</param>
/// <param name="Url">Where the picture leads, or null.</param>
public sealed record EmailItem(string Name, string? PictureUrl, string Ground, string Number, string? Note = null, string? Url = null);
