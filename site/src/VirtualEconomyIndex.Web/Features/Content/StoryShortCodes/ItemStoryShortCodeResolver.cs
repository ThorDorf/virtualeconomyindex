using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{show:item}}</c>: one item, large on its colour. <c>{{pair:item:item}}</c>: two items against each other. An item is
/// <c>item-slug</c> or <c>item-slug/variant-slug</c>. Without a price for each of them the block is left out.
/// </summary>
public sealed class ItemStoryShortCodeResolver(StoryPanelFactory panels, IOptions<TableShortCodeOptions> tableOptions) : IShortCodeResolver
{
    internal const string PanelsPartialPath = "~/Pages/EditorialBlocks/Story/_StoryPanels.cshtml";

    private static readonly Dictionary<string, int> ItemCounts = new(StringComparer.Ordinal) { ["show"] = 1, ["pair"] = 2 };

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return ItemCounts.ContainsKey(invocation.Name);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        if (invocation.Arguments.Count != ItemCounts[invocation.Name])
        {
            return null;
        }

        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        var found = new List<StoryPanel>();
        foreach (var argument in invocation.Arguments)
        {
            if (!ItemReference.TryParse(argument, out var reference) || await panels.CreateAsync(gameSlug, reference, cancellationToken) is not { } built)
            {
                return null;
            }

            found.Add(built.Panel);
        }

        return new BlockShortCodeResult(PanelsPartialPath, found.Count == 2 ? StoryPanelFactory.Pair(found[0], found[1]) : new StoryPanelsViewModel(found));
    }
}
