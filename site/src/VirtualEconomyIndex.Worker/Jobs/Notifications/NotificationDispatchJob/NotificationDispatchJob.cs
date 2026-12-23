using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

/// <summary>Sends every notification that is due, at every scheduled call (task ACC-008).</summary>
public sealed class NotificationDispatchJob(INotificationDispatcher dispatcher) : IBackgroundJob
{
    public string Name => nameof(NotificationDispatchJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var summary = await dispatcher.DispatchDueAsync(context.DeadlineUtc, cancellationToken).ConfigureAwait(false);
        return JobStepResult.Completed(
            summary.Sent,
            summary.Failed,
            $"Notifications: {summary.Claimed} claimed, {summary.Sent} sent, {summary.Failed} failed, {summary.Held} held");
    }
}
