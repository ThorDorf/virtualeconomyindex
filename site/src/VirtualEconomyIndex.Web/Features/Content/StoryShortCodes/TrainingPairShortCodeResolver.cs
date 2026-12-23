using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{training-pair:way:way}}</c>: what two ways to train cost, against each other. A way is written as in
/// <see cref="TrainingStory"/>. Without a price for both the block is left out.
/// </summary>
public sealed class TrainingPairShortCodeResolver(TrainingStory story, IOptions<TableShortCodeOptions> tableOptions) : IShortCodeResolver
{
    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "training-pair", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        return invocation.Arguments is [var first, var second]
            && await story.CreatePanelAsync(gameSlug, first, cancellationToken) is { } firstPanel
            && await story.CreatePanelAsync(gameSlug, second, cancellationToken) is { } secondPanel
            ? new BlockShortCodeResult(ItemStoryShortCodeResolver.PanelsPartialPath, StoryPanelFactory.Pair(firstPanel, secondPanel))
            : null;
    }
}
