using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{show:item}}</c>: one item, large on its colour. <c>{{pair:item:item}}</c>: two items against each other. An item is
/// <c>item-slug</c> or <c>item-slug/variant-slug</c>, with <c>@game-slug</c> behind it for an item of another game. Without a
/// price for each of them the block is left out. <c>{{board:item:item…}}</c>: up to 12 items beside each other; one without a
/// price is left out.
/// </summary>
public sealed class ItemStoryShortCodeResolver(StoryPanelFactory panels, IOptions<TableShortCodeOptions> tableOptions) : IShortCodeResolver
{
    internal const string PanelsPartialPath = "~/Pages/EditorialBlocks/Story/_StoryPanels.cshtml";

    private static readonly Dictionary<string, int> ItemCounts = new(StringComparer.Ordinal) { ["show"] = 1, ["pair"] = 2 };
    private const string BoardName = "board";
    private const string BoardPartialPath = "~/Pages/EditorialBlocks/Story/_StoryBoard.cshtml";
    private const int MaximumBoardLength = 12;

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return invocation.Name == BoardName || ItemCounts.ContainsKey(invocation.Name);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        var isBoard = invocation.Name == BoardName;
        if (isBoard ? invocation.Arguments.Count is 0 or > MaximumBoardLength : invocation.Arguments.Count != ItemCounts[invocation.Name])
        {
            return null;
        }

        var found = new List<StoryPanel>();
        foreach (var argument in invocation.Arguments)
        {
            if (await panels.CreateAsync(gameSlug, argument, cancellationToken) is { } built)
            {
                found.Add(built.Panel);
            }
            else if (!isBoard)
            {
                return null;
            }
        }

        if (isBoard)
        {
            return found.Count == 0 ? null : new BlockShortCodeResult(BoardPartialPath, new StoryBoardViewModel([.. found.Select(StoryBoardEntry.Of)], null));
        }

        return new BlockShortCodeResult(PanelsPartialPath, found.Count == 2 ? StoryPanelFactory.Pair(found[0], found[1]) : new StoryPanelsViewModel(found));
    }
}
