using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>Writes the weekly email on its day, sends the owner an example, and queues it for the readers once it is approved and its time has come.</summary>
public sealed class WeeklyEmailJob(WeeklyEmailEditor editor, IConfiguration configuration, IOptions<NewsletterOptions> options, TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(WeeklyEmailJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        if (!NewsletterOptions.IsOn(configuration))
        {
            return JobStepResult.Completed(0, 0, "Weekly email: switched off");
        }

        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var issue = await editor.FindNewestAsync(cancellationToken);
        if (now.DayOfWeek == settings.DayOfWeek && TimeOnly.FromDateTime(now) >= settings.WriteAtUtc && issue?.IssueDate != today)
        {
            if (await editor.WriteAsync(today, cancellationToken) is not { } written)
            {
                return JobStepResult.Completed(0, 0, "Weekly email: too little to tell");
            }

            await editor.SendExampleAsync(written, cancellationToken);
            return JobStepResult.Completed(1, 0, "Weekly email: written");
        }

        if (issue is null || now < editor.SendAtUtc(issue))
        {
            return JobStepResult.Completed(0, 0, "Weekly email: nothing to do");
        }

        switch (issue.State)
        {
            case NewsletterIssueState.Draft when now > editor.SendAtUtc(issue).AddMinutes(settings.ApprovalGraceMinutes):
                await editor.SetStateAsync(issue, NewsletterIssueState.Cancelled, cancellationToken);
                return JobStepResult.Completed(0, 0, "Weekly email: nobody approved it in time");
            case NewsletterIssueState.Approved:
                var queued = await editor.QueueForReadersAsync(issue, cancellationToken);
                return JobStepResult.Completed(queued, 0, $"Weekly email: queued for {queued} readers");
            default:
                return JobStepResult.Completed(0, 0, "Weekly email: nothing to do");
        }
    }
}
