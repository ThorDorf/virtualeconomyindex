namespace VirtualEconomyIndex.Notifications.Delivery;

public enum NotificationSendStatus
{
    Sent,

    /// <summary>Worth another attempt later.</summary>
    TransientFailure,

    /// <summary>This recipient or message will never work.</summary>
    PermanentFailure,

    /// <summary>Our own account with the provider is the problem, so the recipient is not at fault: try again later without counting an attempt.</summary>
    ProviderUnavailable,
}
