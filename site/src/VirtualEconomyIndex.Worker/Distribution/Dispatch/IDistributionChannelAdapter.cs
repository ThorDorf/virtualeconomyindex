namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <summary>Sends one post to one platform through its official interface. It never replies, follows, likes or mentions.</summary>
public interface IDistributionChannelAdapter
{
    /// <summary>The key of the channel under <c>Distribution:Channels</c>.</summary>
    string ChannelName { get; }

    /// <summary>True when the login of the channel is in the configuration.</summary>
    bool IsConfigured { get; }

    Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken);
}
