using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

/// <summary>Sends the owner the visitors of yesterday, once each morning.</summary>
public sealed class MorningEmailJob(MorningEmailSender sender, IOptions<MorningEmailOptions> options, TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(MorningEmailJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (TimeOnly.FromDateTime(now) < options.Value.SendAtUtc)
        {
            return JobStepResult.Completed(0, 0, "Morning email: not yet");
        }

        var yesterday = DateOnly.FromDateTime(now).AddDays(-1);
        return await sender.SendOnceAsync(yesterday, cancellationToken)
            ? JobStepResult.Completed(1, 0, "Morning email: queued")
            : JobStepResult.Completed(0, 0, "Morning email: nothing to do");
    }
}
