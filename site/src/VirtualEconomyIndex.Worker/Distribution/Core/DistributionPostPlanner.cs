using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;

namespace VirtualEconomyIndex.Worker.Distribution.Core;

internal sealed class DistributionPostPlanner(
    IDistributionPostStore store,
    DistributionImageStore images,
    IEnumerable<IDistributionChannelAdapter> adapters,
    IOptions<DistributionOptions> options,
    TimeProvider timeProvider) : IDistributionPostPlanner
{
    private const string LanguageCode = "en";

    private readonly List<string> channels = [.. adapters
        .Where(adapter => adapter.IsConfigured && options.Value.IsChannelEnabled(adapter.ChannelName))
        .Select(adapter => adapter.ChannelName)];

    public bool HasChannel => channels.Count > 0;

    public async Task<int> PlanAsync(DistributionPostContent content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!HasChannel)
        {
            return 0;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fileName = await images.WriteAsync(content.DeduplicationKey, content.ImagePng, cancellationToken).ConfigureAwait(false);
        return await store.AddAsync(
            [.. channels.Select(channelName => new DistributionPost
            {
                CreatedAtUtc = now,
                PostType = content.PostType,
                ChannelName = channelName,
                Text = content.Text(options.Value.Channels[channelName].MaximumTextLength),
                ImageFileName = fileName,
                AlternativeText = content.AlternativeText,
                ReplyText = content.ReplyText,
                LinkTitle = content.LinkTitle,
                TargetUrl = DistributionLinkBuilder.Build(options.Value.SiteBaseUrl, content.TargetPath, channelName, content.PostType),
                ScheduledAtUtc = now,
                State = DistributionPostState.Draft,
                ApprovalState = DistributionApprovalState.NotRequired,
                DeduplicationKey = $"{content.DeduplicationKey}:{channelName}:{LanguageCode}",
                LanguageCode = LanguageCode,
            })],
            cancellationToken).ConfigureAwait(false);
    }

    public void DeleteOldImages() => images.DeleteOld();
}
