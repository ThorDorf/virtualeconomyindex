namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>The colour behind the picture of an item in an email.</summary>
public interface IEmailGround
{
    /// <summary>A colour as a mail program understands it, such as <c>#ffd0c7</c>.</summary>
    string ColourOf(string? imageSourceUrl);
}
