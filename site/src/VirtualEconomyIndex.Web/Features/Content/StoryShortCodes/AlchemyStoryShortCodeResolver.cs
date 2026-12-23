using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// Blocks about High Level Alchemy: <c>{{alchemy:best}}</c>, what the best item of today costs against the coins the spell gives for
/// it; <c>{{alchemy:item:slug}}</c>, the same for any item; <c>{{alchemy:board:count}}</c>, the best items with the profit of a cast.
/// </summary>
public sealed class AlchemyStoryShortCodeResolver(
    HighAlchemyRanking ranking,
    StoryPanelFactory panels,
    IItemPageQuery itemPageQuery,
    IOptions<TableShortCodeOptions> tableOptions) : IShortCodeResolver
{
    private const int MaximumBoardLength = 12;

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "alchemy", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = string.IsNullOrWhiteSpace(context.GameSlug) ? tableOptions.Value.GameSlug : context.GameSlug;
        if (await ranking.GetAsync(gameSlug, cancellationToken) is not { Entries: [{ Item: var best }, ..] } result)
        {
            return null;
        }

        switch (invocation.Arguments)
        {
            case ["best"]:
                return Pair(new StoryPanel(best.ImageSourceUrl, panels.Tint(best.ImageSourceUrl, gameSlug), best.Name, panels.Text("AlchemyPrice"), panels.Money(best.Price), best.ItemPagePath), best.AlchemyValue);
            case ["item", var slug]:
                var attributes = GameAttributeSerializer.Deserialize<PlayerExchangeItemAttributes>((await itemPageQuery.GetAsync(gameSlug, slug, cancellationToken))?.Item.AttributesJson);
                return attributes?.HighAlchemyValue is { } value && await panels.CreateAsync(gameSlug, slug, cancellationToken) is { } built
                    ? Pair(built.Panel with { Kind = panels.Text("AlchemyPrice") }, value)
                    : null;
            case ["board", var length] when int.TryParse(length, out var count) && count is > 0 and <= MaximumBoardLength:
                return new BlockShortCodeResult(
                    ItemStoryShortCodeResolver.BoardPartialPath,
                    new StoryBoardViewModel([.. result.Entries.Take(count).Select(entry => Entry(entry.Item))], panels.Text("AlchemyBoardNote")));
            default:
                return null;
        }

        BlockShortCodeResult Pair(StoryPanel item, decimal coins) => new(
            ItemStoryShortCodeResolver.PanelsPartialPath,
            StoryPanelFactory.Pair(item, new StoryPanel(
                result.Alchemy.RuneImageSourceUrl,
                panels.Tint(result.Alchemy.RuneImageSourceUrl, gameSlug),
                panels.Text("AlchemySpell"),
                panels.Text("AlchemySpellKind"),
                panels.Money(coins),
                item.Url)));

        StoryBoardEntry Entry(HighAlchemyItemReadModel item) => new(
            item.Name, item.ImageSourceUrl, panels.Tint(item.ImageSourceUrl, gameSlug), "+" + panels.Money(item.ProfitPerCast), item.ItemPagePath);
    }
}
