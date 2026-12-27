using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>The <c>Notifications</c> configuration section.</summary>
public sealed class NotificationsOptions
{
    public const string SectionName = "Notifications";

    /// <summary>The start of every link in a message.</summary>
    [Required]
    [Url]
    public string SiteBaseUrl { get; set; } = string.Empty;

    /// <summary>The switch of each channel, by the name of its <see cref="NotificationChannelType"/>.</summary>
    public Dictionary<string, NotificationChannelOptions> Channels { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsEnabled(NotificationChannelType channelType) =>
        Channels.TryGetValue(channelType.ToString(), out var channel) && channel.Enabled;

    /// <summary>The absolute address of a path of the site.</summary>
    public string BuildUrl(string path) => SiteBaseUrl.TrimEnd('/') + path;

    /// <summary>The absolute address of a picture on this site or elsewhere. Null for a stored key that is no address, so that no email shows a broken picture.</summary>
    public string? BuildPictureUrl(string? address) => address switch
    {
        ['/', ..] => BuildUrl(address),
        not null when address.StartsWith("https://", StringComparison.Ordinal) => address,
        _ => null,
    };
}
