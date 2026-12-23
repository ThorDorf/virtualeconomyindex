using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// <c>{{show:item}}</c>: one item, large on its colour. <c>{{pair:item:item}}</c>: two items against each other. An item is
/// <c>item-slug</c> or <c>item-slug/variant-slug</c>, with <c>@game-slug</c> behind it for an item of another game. Without a
/// price for each of them the block is left out. <c>{{board:item:item…}}</c>: up to 12 items beside each other; one without a
/// price is left out. <c>{{closeup:shadow|stamp:item:item}}</c>: the same place on two trading cards, large; of one card only the
/// picture is shown, without its name and price.
/// </summary>
public sealed class ItemStoryShortCodeResolver(StoryPanelFactory panels, IOptions<TableShortCodeOptions> tableOptions, IOptions<TradingCardOptions> cardOptions) : IShortCodeResolver
{
    internal const string PanelsPartialPath = "~/Pages/EditorialBlocks/Story/_StoryPanels.cshtml";

    private static readonly Dictionary<string, int> ItemCounts = new(StringComparer.Ordinal) { ["show"] = 1, ["pair"] = 2 };
    private const string BoardName = "board";
    private const string CloseUpName = "closeup";
    internal const string BoardPartialPath = "~/Pages/EditorialBlocks/Story/_StoryBoard.cshtml";
    private const int MaximumBoardLength = 12;

    /// <summary>The places the style sheet can show close up.</summary>
    private static readonly string[] Details = ["shadow", "stamp"];

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return invocation.Name is BoardName or CloseUpName || ItemCounts.ContainsKey(invocation.Name);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        return invocation.Name switch
        {
            BoardName => await BuildBoardAsync(gameSlug, invocation.Arguments, cancellationToken),
            CloseUpName => invocation.Arguments is [var detail, ..] and { Count: 2 or 3 } && Details.Contains(detail)
                ? await BuildPanelsAsync(gameSlug, [.. invocation.Arguments.Skip(1)], detail, cancellationToken)
                : null,
            _ => invocation.Arguments.Count == ItemCounts[invocation.Name]
                ? await BuildPanelsAsync(gameSlug, invocation.Arguments, detail: null, cancellationToken)
                : null,
        };
    }

    private async Task<ShortCodeResult?> BuildPanelsAsync(string gameSlug, IReadOnlyList<string> items, string? detail, CancellationToken cancellationToken)
    {
        var found = new List<StoryPanel>();
        foreach (var item in items)
        {
            if (await panels.CreateAsync(gameSlug, item, cancellationToken) is not { } built)
            {
                return null;
            }

            found.Add(built.Panel);
        }

        var model = found.Count == 2 ? StoryPanelFactory.Pair(found[0], found[1]) : new StoryPanelsViewModel(found);
        if (detail is not null && found.Count == 1)
        {
            model = new StoryPanelsViewModel([found[0] with { Number = string.Empty }]);
        }

        return new BlockShortCodeResult(PanelsPartialPath, model with { AreCards = cardOptions.Value.Games.ContainsKey(gameSlug), Detail = detail });
    }

    private async Task<ShortCodeResult?> BuildBoardAsync(string gameSlug, IReadOnlyList<string> items, CancellationToken cancellationToken)
    {
        if (items.Count is 0 or > MaximumBoardLength)
        {
            return null;
        }

        var entries = new List<StoryBoardEntry>();
        foreach (var item in items)
        {
            if (await panels.CreateAsync(gameSlug, item, cancellationToken) is { } built)
            {
                entries.Add(StoryBoardEntry.Of(built.Panel));
            }
        }

        return entries.Count == 0 ? null : new BlockShortCodeResult(BoardPartialPath, new StoryBoardViewModel(entries, null));
    }
}
