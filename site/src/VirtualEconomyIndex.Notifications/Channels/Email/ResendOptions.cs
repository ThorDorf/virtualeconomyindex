namespace VirtualEconomyIndex.Notifications.Channels.Email;

/// <summary>The <c>Email:Resend</c> configuration section. The key comes from the environment only.</summary>
public sealed class ResendOptions
{
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;
}
