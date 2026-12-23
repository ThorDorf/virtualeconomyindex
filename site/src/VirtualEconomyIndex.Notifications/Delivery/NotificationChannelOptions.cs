namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>One <c>Notifications:Channels:&lt;Name&gt;</c> entry.</summary>
public sealed class NotificationChannelOptions
{
    /// <summary>While false, messages of the channel wait in the queue.</summary>
    public bool Enabled { get; set; }
}
