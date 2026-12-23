using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>The message about one update that waits in the outbox.</summary>
public sealed record OwnerNotice(NotificationChannelType ChannelType, string RecipientAddress, string TemplateName, string PayloadJson);
